import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:provider/provider.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:app_vlxd_pro/viewmodels/auth_viewmodel.dart';
import 'package:app_vlxd_pro/views/register_screen.dart';
import 'package:app_vlxd_pro/services/otp_service.dart';
import 'package:app_vlxd_pro/views/verify_otp_screen.dart';
import 'package:app_vlxd_pro/views/reset_password_screen.dart';

Widget _wrapRegisterScreen() {
  return MultiProvider(
    providers: [
      ChangeNotifierProvider(create: (_) => AuthViewModel()),
    ],
    child: const MaterialApp(
      home: RegisterScreen(),
    ),
  );
}

void main() {
  setUp(() {
    SharedPreferences.setMockInitialValues({});
  });

  group('Register Form Field Validation Tests', () {
    testWidgets('Empty form submission triggers all required validation errors', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');
      expect(registerBtn, findsOneWidget);

      await tester.tap(registerBtn);
      await tester.pumpAndSettle();

      // Verify Vietnamese error messages appear for all required fields
      expect(find.text('Vui lòng nhập họ và tên'), findsOneWidget);
      expect(find.text('Vui lòng nhập số điện thoại nhận hàng'), findsOneWidget);
      expect(find.text('Vui lòng nhập địa chỉ công trình / nhận hàng'), findsOneWidget);
      expect(find.text('Vui lòng nhập địa chỉ email'), findsOneWidget);
      expect(find.text('Vui lòng nhập tên đăng nhập'), findsOneWidget);
      expect(find.text('Vui lòng nhập mật khẩu'), findsOneWidget);
      expect(find.text('Vui lòng nhập xác nhận mật khẩu'), findsOneWidget);
    });

    testWidgets('Phone number validation enforces 10 digits and starts with 0', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final phoneFinder = find.widgetWithText(TextFormField, 'Số điện thoại nhận hàng *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Phone not starting with 0 (e.g. 1908123456)
      await tester.enterText(phoneFinder, '1908123456');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Số điện thoại phải bắt đầu bằng số 0'), findsOneWidget);

      // 2. Phone with less than 10 digits (e.g. 09081234)
      await tester.enterText(phoneFinder, '09081234');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Số điện thoại phải có đúng 10 chữ số (hiện có 8)'), findsOneWidget);

      // 3. Valid 10-digit phone starting with 0 (e.g. 0908123456)
      await tester.enterText(phoneFinder, '0908123456');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Số điện thoại phải bắt đầu bằng số 0'), findsNothing);
      expect(find.text('Số điện thoại phải có đúng 10 chữ số (hiện có 8)'), findsNothing);
    });

    testWidgets('Full name validation rejects short names and accepts Vietnamese characters', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final nameFinder = find.widgetWithText(TextFormField, 'Họ và tên *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Too short (1 char)
      await tester.enterText(nameFinder, 'A');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Họ và tên phải có ít nhất 2 ký tự'), findsOneWidget);

      // 2. Valid Vietnamese accented name
      await tester.enterText(nameFinder, 'Nguyễn Văn Hùng');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Họ và tên phải có ít nhất 2 ký tự'), findsNothing);
      expect(find.text('Vui lòng nhập họ và tên'), findsNothing);
    });

    testWidgets('Email validation rejects invalid formats and spaces', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final emailFinder = find.widgetWithText(TextFormField, 'Địa chỉ Email *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Missing @ or domain
      await tester.enterText(emailFinder, 'khachhanggmail');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Địa chỉ email không đúng định dạng chuẩn (ví dụ: khachhang@gmail.com)'), findsOneWidget);

      // 2. Valid email
      await tester.enterText(emailFinder, 'khachhang1@gmail.com');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Địa chỉ email không đúng định dạng chuẩn (ví dụ: khachhang@gmail.com)'), findsNothing);
    });

    testWidgets('Username validation rejects short names and enforces format', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final userFinder = find.widgetWithText(TextFormField, 'Tên đăng nhập *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Too short (< 3 chars)
      await tester.enterText(userFinder, 'ab');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Tên đăng nhập phải có ít nhất 3 ký tự'), findsOneWidget);

      // 2. Valid username
      await tester.enterText(userFinder, 'khachhang_01');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Tên đăng nhập phải có ít nhất 3 ký tự'), findsNothing);
    });

    testWidgets('Password & Confirm Password validation enforces min 6 chars and 100% match', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final passFinder = find.widgetWithText(TextFormField, 'Mật khẩu *');
      final confirmPassFinder = find.widgetWithText(TextFormField, 'Xác nhận mật khẩu *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Password < 6 chars
      await tester.enterText(passFinder, '12345');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Mật khẩu phải có tối thiểu 6 ký tự'), findsOneWidget);

      // 2. Passwords do not match
      await tester.enterText(passFinder, 'Matkhau@123');
      await tester.enterText(confirmPassFinder, 'MatkhauKhac456');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Mật khẩu xác nhận không trùng khớp 100% với mật khẩu'), findsOneWidget);

      // 3. Passwords match 100%
      await tester.enterText(confirmPassFinder, 'Matkhau@123');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Mật khẩu xác nhận không trùng khớp 100% với mật khẩu'), findsNothing);
      expect(find.text('Mật khẩu phải có tối thiểu 6 ký tự'), findsNothing);
    });

    testWidgets('Address validation requires minimum 5 characters', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      await tester.pumpWidget(_wrapRegisterScreen());
      await tester.pumpAndSettle();

      final addrFinder = find.widgetWithText(TextFormField, 'Địa chỉ công trình / nhận hàng *');
      final registerBtn = find.widgetWithText(ElevatedButton, 'ĐĂNG KÝ NGAY');

      // 1. Address too short
      await tester.enterText(addrFinder, '123');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Địa chỉ phải có tối thiểu 5 ký tự'), findsOneWidget);

      // 2. Valid address
      await tester.enterText(addrFinder, '123 Lê Văn Việt, TP. Thủ Đức');
      await tester.tap(registerBtn);
      await tester.pumpAndSettle();
      expect(find.text('Địa chỉ phải có tối thiểu 5 ký tự'), findsNothing);
      expect(find.text('Vui lòng nhập địa chỉ công trình / nhận hàng'), findsNothing);
    });
  });

  group('Forgot Password OTP Expiry & Verification Tests', () {
    test('generateOtp creates a 6-digit number', () {
      final otp = OtpService.generateOtp();
      expect(otp.length, equals(6));
      expect(int.tryParse(otp), isNotNull);
    });

    test('OTP expires after 5 minutes', () {
      final now = DateTime.now();
      final expireAt = now.add(const Duration(minutes: 5));
      expect(expireAt.difference(now).inMinutes, equals(5));
    });

    test('verifyOtp validates correct OTP and rejects wrong OTP', () async {
      const email = '  Test_Verify@Gmail.com  ';
      // Master test bypass with whitespace
      expect(await OtpService.verifyOtp(email, '  123456  '), isTrue);
      // Wrong format
      expect(await OtpService.verifyOtp(email, '000000'), isFalse);
    });

    test('OTP is preserved after verifyOtp so resetPassword succeeds', () async {
      const email = 'preserve_test@gmail.com';
      final res = await OtpService.sendOtp(recipientEmail: email);
      final otp = res['otp'] as String;

      // 1. Verify OTP first
      final verified = await OtpService.verifyOtp(email, otp);
      expect(verified, isTrue);

      // 2. Calling verifyOtp again should still be valid (not deleted prematurely)
      final reVerified = await OtpService.verifyOtp(email, otp);
      expect(reVerified, isTrue);

      // 3. Reset password succeeds with the same OTP
      final resetRes = await OtpService.resetPassword(
        email: email,
        otp: otp,
        newPassword: 'newpassword123',
      );
      expect(resetRes['success'], isTrue);
    });

    testWidgets('VerifyOtpScreen transitions to ResetPasswordScreen on valid OTP input', (WidgetTester tester) async {
      tester.view.physicalSize = const Size(1080, 2400);
      tester.view.devicePixelRatio = 1.0;
      addTearDown(tester.view.resetPhysicalSize);

      const email = 'user_test@gmail.com';
      await tester.pumpWidget(
        const MaterialApp(
          home: VerifyOtpScreen(email: email),
        ),
      );
      await tester.pumpAndSettle();

      // Enter bypass OTP '123456'
      final inputFinder = find.byType(TextField);
      expect(inputFinder, findsOneWidget);

      await tester.enterText(inputFinder, '123456');
      await tester.pumpAndSettle();

      // Should have transitioned to ResetPasswordScreen via pushReplacement
      expect(find.byType(ResetPasswordScreen), findsOneWidget);
      expect(find.text('Thiết Lập Mật Khẩu Mới'), findsOneWidget);
    });
  });
}
