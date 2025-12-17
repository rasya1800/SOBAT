import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '/configs/app_routes.dart';
import '/features/f_auth/controllers/auth_controller.dart';
import 'package:pin_code_fields/pin_code_fields.dart';

class AuthLoginScreen extends GetView<AuthController> {
  const AuthLoginScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Stack(
      children: [
        Positioned.fill(
          child: Image.asset('assets/bg_main.png', fit: BoxFit.fill),
        ),
        Scaffold(
          appBar: AppBar(
            backgroundColor: Colors.transparent,
            toolbarHeight: 100,
            leading: IconButton(
              icon: const Icon(Icons.arrow_back, color: Colors.white),
              onPressed: () => Get.back(),
            ),
            title: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3.0),
              child: Image.asset('assets/logo.png', height: 80),
            ),
          ),
          backgroundColor: Colors.transparent,
          body: SafeArea(
            child: SingleChildScrollView(
              padding: const EdgeInsets.symmetric(horizontal: 24),
              child: Column(
                children: [
                  const SizedBox(height: 20),
                  const Text(
                    'Sangat simple untuk memulai dapat point lohh...\nMasukan no hp anda untuk memulai',
                    style: TextStyle(fontSize: 14, color: Colors.white),
                    textAlign: TextAlign.center,
                  ),
                  const SizedBox(height: 80),

                  Container(
                    padding: const EdgeInsets.all(10),
                    decoration: BoxDecoration(
                      color: Colors.transparent,
                      // borderRadius: BorderRadius.circular(8),
                      // border: Border.all(color: Color(0xFF12429A)),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        // Nomor HP
                        const Text(
                          'No. HP',
                          style: TextStyle(
                            fontSize: 14,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        const SizedBox(height: 5),
                        Row(
                          children: [
                            Container(
                              padding: const EdgeInsets.symmetric(
                                horizontal: 12,
                                vertical: 14,
                              ),
                              decoration: BoxDecoration(
                                color: Colors.white,
                                // borderRadius: BorderRadius.circular(8),
                                // border: Border.all(color: Colors.black),
                              ),
                              child: const Text(
                                '+62',
                                style: TextStyle(fontWeight: FontWeight.bold),
                              ),
                            ),
                            const SizedBox(width: 8),
                            Expanded(
                              child: TextField(
                                controller: controller
                                    .phoneC, // ⬅️ pakai AuthController
                                keyboardType: TextInputType.phone,
                                decoration: InputDecoration(
                                  filled: true,
                                  fillColor: Colors.white,
                                  hintText: '81234567890',
                                  contentPadding: const EdgeInsets.symmetric(
                                    horizontal: 12,
                                  ),
                                  focusedBorder: OutlineInputBorder(
                                    borderRadius: BorderRadius.circular(8),
                                    borderSide: const BorderSide(
                                      color: Colors.black,
                                      width: 2,
                                    ),
                                  ),
                                ),
                              ),
                            ),
                          ],
                        ),
                        const SizedBox(height: 5),

                        const Text(
                          'PIN',
                          style: TextStyle(
                            fontSize: 14,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                        const SizedBox(height: 8),

                        // PIN 6 digit (bind ke controller.pinC)
                        PinCodeTextField(
                          appContext: context,
                          length: 6,
                          keyboardType: TextInputType.number,
                          animationType: AnimationType.fade,
                          obscureText: true,
                          obscuringCharacter: '•',
                          // kalau versi package kamu support 'controller', aktifkan baris ini:
                          // controller: controller.pinC,
                          onChanged: (val) {
                            controller.pinC.text = val; // ⬅️ pastikan tersimpan
                          },
                          onCompleted: (val) {
                            controller.pinC.text = val; // ⬅️ jaga-jaga
                          },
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
                            selectedColor: Colors.white,
                          ),
                          enableActiveFill: true,
                        ),

                        // Aksi
                        Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [],
                        ),
                        Row(
                          mainAxisAlignment: MainAxisAlignment.spaceBetween,
                          children: [
                            TextButton(
                              onPressed: () {
                                Get.toNamed(
                                  AppRoutes.AUTHFORGOT,
                                  arguments: {'noHp': controller.phoneC.text},
                                );
                              },
                              child: const Text(
                                'Lupa PIN?',
                                style: TextStyle(
                                  color: Color(0xFF12429A),
                                  fontWeight: FontWeight.w600,
                                ),
                              ),
                            ),
                            Obx(
                              () => ElevatedButton(
                                onPressed: controller.loading.value
                                    ? null
                                    : () async {
                                        final ok = await controller
                                            .login(); // ⬅️ panggil API
                                        // login() kamu sudah navigate ke DASHBOARD
                                      },
                                style: ElevatedButton.styleFrom(
                                  backgroundColor: const Color(0xFF12429A),
                                  padding: const EdgeInsets.symmetric(
                                    horizontal: 20,
                                    vertical: 12,
                                  ),
                                  shape: RoundedRectangleBorder(
                                    borderRadius: BorderRadius.circular(8),
                                  ),
                                ),
                                child: controller.loading.value
                                    ? const SizedBox(
                                        width: 18,
                                        height: 18,
                                        child: CircularProgressIndicator(
                                          strokeWidth: 2,
                                          color: Colors.white,
                                        ),
                                      )
                                    : const Text(
                                        'Masuk',
                                        style: TextStyle(color: Colors.white),
                                      ),
                              ),
                            ),
                          ],
                        ),
                        TextButton(
                          onPressed: () {
                            Get.toNamed(
                              AppRoutes.AUTH,
                              arguments: {'noHp': controller.phoneC.text},
                            );
                          },
                          child: const Text(
                            'Belum memiliki Akun? Silahkan Daftar',
                            style: TextStyle(
                              color: Color(0xFF12429A),
                              fontWeight: FontWeight.w600,
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),

                  const SizedBox(height: 32),
                ],
              ),
            ),
          ),
        ),
      ],
    );
  }
}
