import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/auth_forgot_pin_controller.dart';
import 'package:flutter/services.dart';
import 'package:pin_code_fields/pin_code_fields.dart';

class AuthForgotPinScreen extends StatelessWidget {
  AuthForgotPinScreen({super.key});
  final c = Get.put(AuthForgotPinController());

  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        Positioned.fill(
          child: Image.asset('assets/bg_main.png', fit: BoxFit.fill),
        ),
        Scaffold(
          backgroundColor: Colors.transparent,
          appBar: AppBar(
            backgroundColor: Colors.transparent,
            toolbarHeight: 120,
            leading: IconButton(
              icon: Icon(Icons.arrow_back, color: Colors.white),
              onPressed: () => Get.back(), // Navigasi balik
            ),
            title: Text(
              "Lupa PIN",
              style: TextStyle(
                color: Colors.white,
                fontSize: 24,
                fontWeight: FontWeight.bold,
              ),
            ),
            actions: [],
          ),
          body: SafeArea(
            child: SingleChildScrollView(
              padding: const EdgeInsets.symmetric(horizontal: 24, vertical: 16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Container(
                    width: double.infinity,
                    padding: const EdgeInsets.all(15),
                    decoration: BoxDecoration(
                      color: Colors.yellow,
                      borderRadius: BorderRadius.circular(8),
                      border: Border.all(color: const Color(0xFF12429A)),
                    ),
                    child: const Text(
                      'Masukkan nomor HP terdaftar untuk menerima OTP.',
                      style: TextStyle(fontSize: 13),
                      textAlign: TextAlign.center,
                    ),
                  ),

                  const SizedBox(height: 16),
                  Row(
                    children: [
                      Container(
                        padding: const EdgeInsets.symmetric(
                          horizontal: 12,
                          vertical: 14,
                        ),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(8),
                        ),
                        child: const Text(
                          '+62',
                          style: TextStyle(fontWeight: FontWeight.bold),
                        ),
                      ),
                      const SizedBox(width: 8),
                      Expanded(
                        child: TextField(
                          controller: c.phoneC,
                          keyboardType: TextInputType.phone,
                          decoration: InputDecoration(
                            filled: true,
                            fillColor: Colors.white,
                            hintText: '81234567890',
                            contentPadding: const EdgeInsets.symmetric(
                              horizontal: 12,
                            ),
                            border: OutlineInputBorder(
                              borderRadius: BorderRadius.circular(8),
                              borderSide: BorderSide.none,
                            ),
                          ),
                        ),
                      ),
                    ],
                  ),
                  const SizedBox(height: 12),

                  // ===== BLOK OTP (hanya sebelum verified) =====
                  Obx(
                    () => c.isOtpVerified.value
                        ? const SizedBox.shrink()
                        : Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              // tombol Kirim OTP
                              ElevatedButton(
                                onPressed: c.loading.value ? null : c.sendOtp,
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: const Color(0xFF12429A),
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(8),
                                  ),
                                ),
                                child: Text(
                                  c.loading.value ? 'Mengirim...' : 'Kirim OTP',
                                  style: const TextStyle(color: Colors.white),
                                ),
                              ),

                              const SizedBox(height: 24),
                              const Text(
                                'Verifikasi OTP',
                                style: TextStyle(color: Colors.black),
                              ),
                              const SizedBox(height: 8),

                              // field OTP
                              PinCodeTextField(
                                appContext: context,
                                length: 6,
                                controller: c.otpC,
                                keyboardType: TextInputType.number,
                                animationType: AnimationType.fade,
                                enableActiveFill: true,
                                errorAnimationController: c.errorAnimOtp,
                                inputFormatters: [
                                  FilteringTextInputFormatter.digitsOnly,
                                ],
                                beforeTextPaste: (t) =>
                                    RegExp(r'^\d{6}$').hasMatch(t ?? ''),
                                pinTheme: PinTheme(
                                  shape: PinCodeFieldShape.box,
                                  borderRadius: BorderRadius.circular(8),
                                  fieldHeight: 50,
                                  fieldWidth: 45,
                                  inactiveFillColor: Colors.white,
                                  activeFillColor: Colors.white,
                                  selectedFillColor: Colors.white,
                                  inactiveColor: Colors.white,
                                  activeColor: Colors.green,
                                  selectedColor: Colors.black,
                                ),
                                onCompleted: (_) =>
                                    FocusScope.of(context).unfocus(),
                              ),

                              const SizedBox(height: 16),

                              // tombol Verify OTP
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton(
                                  onPressed: c.loading.value
                                      ? null
                                      : c.verifyOtpOnly,
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF12429A),
                                    padding: const EdgeInsets.symmetric(
                                      vertical: 14,
                                    ),
                                    shape: RoundedRectangleBorder(
                                      borderRadius: BorderRadius.circular(8),
                                    ),
                                  ),
                                  child: Text(
                                    c.loading.value
                                        ? 'Memproses...'
                                        : 'Verify OTP',
                                    style: const TextStyle(
                                      fontSize: 18,
                                      color: Colors.white,
                                    ),
                                  ),
                                ),
                              ),
                            ],
                          ),
                  ),

                  const SizedBox(height: 16),

                  // ===== BLOK PIN (muncul setelah verified) =====
                  Obx(
                    () => c.isOtpVerified.value
                        ? Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              const Text(
                                'PIN Baru',
                                style: TextStyle(color: Colors.black),
                              ),
                              const SizedBox(height: 8),
                              PinCodeTextField(
                                appContext: context,
                                length: 6,
                                controller: c.newPinC,
                                focusNode: c.focusNewPin,
                                keyboardType: TextInputType.number,
                                animationType: AnimationType.fade,
                                obscureText: true,
                                obscuringCharacter: '•',
                                enableActiveFill: true,
                                errorAnimationController: c.errorAnimNewPin,
                                inputFormatters: [
                                  FilteringTextInputFormatter.digitsOnly,
                                ],
                                beforeTextPaste: (t) =>
                                    RegExp(r'^\d{6}$').hasMatch(t ?? ''),
                                pinTheme: PinTheme(
                                  shape: PinCodeFieldShape.box,
                                  borderRadius: BorderRadius.circular(8),
                                  fieldHeight: 50,
                                  fieldWidth: 45,
                                  inactiveFillColor: Colors.white,
                                  activeFillColor: Colors.white,
                                  selectedFillColor: Colors.white,
                                  inactiveColor: Colors.white,
                                  activeColor: Colors.green,
                                  selectedColor: Colors.black,
                                ),
                                onCompleted: (_) => FocusScope.of(
                                  context,
                                ).requestFocus(c.focusConfirmPin),
                              ),

                              const SizedBox(height: 12),
                              const Text(
                                'Konfirmasi PIN Baru',
                                style: TextStyle(color: Colors.black),
                              ),
                              const SizedBox(height: 8),
                              PinCodeTextField(
                                appContext: context,
                                length: 6,
                                controller: c.confirmPinC,
                                focusNode: c.focusConfirmPin,
                                keyboardType: TextInputType.number,
                                animationType: AnimationType.fade,
                                obscureText: true,
                                obscuringCharacter: '•',
                                enableActiveFill: true,
                                errorAnimationController: c.errorAnimConfirmPin,
                                inputFormatters: [
                                  FilteringTextInputFormatter.digitsOnly,
                                ],
                                beforeTextPaste: (t) =>
                                    RegExp(r'^\d{6}$').hasMatch(t ?? ''),
                                pinTheme: PinTheme(
                                  shape: PinCodeFieldShape.box,
                                  borderRadius: BorderRadius.circular(8),
                                  fieldHeight: 50,
                                  fieldWidth: 45,
                                  inactiveFillColor: Colors.white,
                                  activeFillColor: Colors.white,
                                  selectedFillColor: Colors.white,
                                  inactiveColor: Colors.white,
                                  activeColor: Colors.green,
                                  selectedColor: Colors.black,
                                ),
                                onCompleted: (pin) {
                                  c.confirmPinC.text = pin;
                                  if (pin != c.newPinC.text) {
                                    c.errorAnimConfirmPin.add(
                                      ErrorAnimationType.shake,
                                    );
                                    Get.snackbar(
                                      'Oops',
                                      'Konfirmasi PIN tidak cocok',
                                    );
                                  }
                                },
                              ),

                              const SizedBox(height: 20),
                              SizedBox(
                                width: double.infinity,
                                child: ElevatedButton(
                                  onPressed: c.loading.value
                                      ? null
                                      : c.verifyAndResetPin,
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF12429A),
                                    padding: const EdgeInsets.symmetric(
                                      vertical: 14,
                                    ),
                                    shape: RoundedRectangleBorder(
                                      borderRadius: BorderRadius.circular(8),
                                    ),
                                  ),
                                  child: Text(
                                    c.loading.value
                                        ? 'Memproses...'
                                        : 'Reset PIN',
                                    style: const TextStyle(
                                      fontSize: 18,
                                      color: Colors.black,
                                    ),
                                  ),
                                ),
                              ),
                            ],
                          )
                        : const SizedBox.shrink(),
                  ),
                ],
              ),
            ),
          ),
        ),
      ],
    );
  }
}
