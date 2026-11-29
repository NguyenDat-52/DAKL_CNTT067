/**
 * VLXD-PRO Input Validation Utility
 * Ràng buộc dữ liệu chuẩn cho Số điện thoại (đúng 10 chữ số) và Số tiền
 */
(function () {
    'use strict';

    var phoneSelectors = 'input[type="tel"], .phone-input, input[name*="SoDienThoai" i], input[name*="Phone" i], #CustomerPhone, #SoDienThoai';

    function applyPhoneAttributes(target) {
        if (!target) return;
        if (!target.getAttribute('maxlength') || target.getAttribute('maxlength') !== '10') {
            target.setAttribute('maxlength', '10');
        }
        if (!target.getAttribute('pattern')) {
            target.setAttribute('pattern', '[0-9]{10}');
        }
        if (!target.getAttribute('inputmode')) {
            target.setAttribute('inputmode', 'numeric');
        }
        if (!target.getAttribute('title')) {
            target.setAttribute('title', 'Số điện thoại phải gồm đúng 10 chữ số (0-9)');
        }
    }

    function initPhoneValidation() {
        // Áp dụng thuộc tính cho toàn bộ ô điện thoại đang có trên trang
        var existing = document.querySelectorAll(phoneSelectors);
        existing.forEach(function (el) {
            applyPhoneAttributes(el);
        });

        // Bắt sự kiện focusin để hỗ trợ các input được render động sau này
        document.addEventListener('focusin', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(phoneSelectors)) {
                applyPhoneAttributes(target);
            }
        });

        document.addEventListener('keypress', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(phoneSelectors)) {
                applyPhoneAttributes(target);
                // Chỉ cho phép phím số 0-9 (ASCII 48-57) và các phím điều hướng
                var charCode = e.which ? e.which : e.keyCode;
                if (charCode > 31 && (charCode < 48 || charCode > 57)) {
                    e.preventDefault();
                    return false;
                }

                // Chặn gõ quá 10 ký tự nếu không đang bôi đen thay thế
                var selStart = target.selectionStart;
                var selEnd = target.selectionEnd;
                if (target.value.length >= 10 && selStart === selEnd) {
                    e.preventDefault();
                    return false;
                }
            }
        });

        document.addEventListener('input', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(phoneSelectors)) {
                // Loại bỏ tất cả ký tự không phải số và giới hạn tối đa đúng 10 chữ số
                var cleanVal = target.value.replace(/[^0-9]/g, '').slice(0, 10);
                if (target.value !== cleanVal) {
                    target.value = cleanVal;
                }

                // Cập nhật custom validity
                if (cleanVal.length > 0 && cleanVal.length < 10) {
                    target.setCustomValidity('Số điện thoại phải gồm đúng 10 chữ số (hiện có ' + cleanVal.length + ' số).');
                } else {
                    target.setCustomValidity('');
                }
            }
        });

        document.addEventListener('paste', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(phoneSelectors)) {
                applyPhoneAttributes(target);
                var pasteData = (e.clipboardData || window.clipboardData).getData('text');
                if (pasteData) {
                    var cleanVal = pasteData.replace(/[^0-9]/g, '').slice(0, 10);
                    e.preventDefault();
                    var current = target.value;
                    var sStart = target.selectionStart || 0;
                    var sEnd = target.selectionEnd || 0;
                    var nextVal = (current.substring(0, sStart) + cleanVal + current.substring(sEnd)).replace(/[^0-9]/g, '').slice(0, 10);
                    target.value = nextVal;
                    target.dispatchEvent(new Event('input', { bubbles: true }));
                }
            }
        });

        // Bắt lỗi submit form nếu số điện thoại không đủ 10 số
        document.addEventListener('submit', function (e) {
            var form = e.target;
            if (form && form.querySelectorAll) {
                var phoneInputs = form.querySelectorAll(phoneSelectors);
                for (var i = 0; i < phoneInputs.length; i++) {
                    var pInput = phoneInputs[i];
                    var val = (pInput.value || '').trim();
                    if (val.length > 0 && val.length !== 10) {
                        e.preventDefault();
                        pInput.focus();
                        pInput.setCustomValidity('Số điện thoại phải gồm đúng 10 chữ số (0-9).');
                        pInput.reportValidity();
                        return false;
                    }
                }
            }
        });
    }

    function initMoneyValidation() {
        // Selector cho các ô nhập số tiền / giá bán / lương
        var moneySelectors = '.money-input, .price-input, input[name*="Gia" i]:not([type="hidden"]), input[name*="Tien" i]:not([type="hidden"]), input[name*="Luong" i]:not([type="hidden"])';

        document.addEventListener('keypress', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(moneySelectors)) {
                var charCode = e.which ? e.which : e.keyCode;
                // Chỉ cho phép 0-9
                if (charCode > 31 && (charCode < 48 || charCode > 57)) {
                    e.preventDefault();
                    return false;
                }

                // Không cho phép số 0 là ký tự đầu tiên
                var currentVal = target.value;
                var selStart = target.selectionStart;
                if ((currentVal === '' || selStart === 0) && charCode === 48) { // 48 is '0'
                    e.preventDefault();
                    return false;
                }
            }
        });

        document.addEventListener('input', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(moneySelectors)) {
                // Loại bỏ ký tự không phải số
                var cleanVal = target.value.replace(/[^0-9]/g, '');

                // Xóa bỏ tất cả số 0 đứng đầu (ví dụ: '0123' -> '123', '0050' -> '50')
                cleanVal = cleanVal.replace(/^0+/, '');

                if (target.value !== cleanVal) {
                    target.value = cleanVal;
                }
            }
        });

        document.addEventListener('paste', function (e) {
            var target = e.target;
            if (target && target.matches && target.matches(moneySelectors)) {
                var pasteData = (e.clipboardData || window.clipboardData).getData('text');
                if (pasteData) {
                    var cleanVal = pasteData.replace(/[^0-9]/g, '').replace(/^0+/, '');
                    e.preventDefault();
                    document.execCommand('insertText', false, cleanVal);
                }
            }
        });
    }

    // Khởi tạo khi DOM sẵn sàng
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', function () {
            initPhoneValidation();
            initMoneyValidation();
        });
    } else {
        initPhoneValidation();
        initMoneyValidation();
    }
})();
