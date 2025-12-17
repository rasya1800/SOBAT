import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';
import '/features/f_dashboard/controllers/dashboard_controller.dart';
import '/configs/app_routes.dart';
import '/features/f_auth/controllers/auth_controller.dart'; // ← controller OTP

class AuthScreen extends StatefulWidget {
  const AuthScreen({super.key});

  @override
  State<AuthScreen> createState() => _AuthScreenState();
}

class _AuthScreenState extends State<AuthScreen> with WidgetsBindingObserver {
  // controller
  final DashboardController dash = Get.put(
    DashboardController(),
    permanent: true,
  );
  final auth = Get.put(AuthController(), permanent: true);

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);

    // coba baca clipboard saat screen dibuka
    Future.microtask(_checkClipboardForOtp);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  // auto-detect OTP saat kembali dari WhatsApp
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) {
      _checkClipboardForOtp();
    }
  }

  Future<void> _checkClipboardForOtp() async {
    try {
      final data = await Clipboard.getData('text/plain');
      final raw = data?.text ?? '';
      final code = raw.replaceAll(RegExp(r'\D'), ''); // ambil hanya angka
      if (code.length == 6) {
        auth.otpC.text = code;
        setState(() {}); // update tombol
      }
    } catch (_) {
      /* ignore */
    }
  }

  bool get _otpReady => auth.otpC.text.trim().length == 6;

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
            toolbarHeight: 120,
            title: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3.0),
              child: Image.asset('assets/logo.png', height: 80),
            ),
            actions: [
              Column(
                mainAxisAlignment: MainAxisAlignment.start,
                children: [
                  Padding(
                    padding: const EdgeInsets.only(top: 8.0, right: 4.0),
                    child: Row(
                      children: [
                        const SizedBox(
                          height: 40,
                          width: 40,
                          child: Icon(
                            Icons.chat,
                            color: Colors.white,
                            size: 28,
                          ),
                        ),
                        const SizedBox(width: 8),
                        const SizedBox(
                          height: 40,
                          width: 40,
                          child: Icon(
                            Icons.menu,
                            color: Colors.white,
                            size: 28,
                          ),
                        ),
                        const SizedBox(width: 8),
                      ],
                    ),
                  ),
                ],
              ),
            ],
          ),
          backgroundColor: Colors.transparent,
          body: SafeArea(
            child: SingleChildScrollView(
              child: Container(
                width: double.infinity,
                padding: const EdgeInsets.symmetric(horizontal: 24),
                child: Column(
                  children: [
                    const SizedBox(height: 20),
                    const Text(
                      'Sangat simple untuk memulai dapat point lohh...\nMasukan no hp anda untuk memulai',
                      style: TextStyle(fontSize: 14, color: Colors.white),
                      textAlign: TextAlign.center,
                    ),
                    const SizedBox(height: 60),

                    // ===== CARD UTAMA =====
                    Container(
                      padding: const EdgeInsets.all(10),
                      child: Column(
                        children: [
                          // phone input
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
                                  controller: auth.phoneC, // ← bind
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
                          const SizedBox(height: 8),

                          // info banner
                          Container(
                            width: double.infinity,
                            padding: const EdgeInsets.all(15),
                            decoration: BoxDecoration(
                              color: Colors.yellow,
                              borderRadius: BorderRadius.circular(8),
                              border: Border.all(
                                color: const Color(0xFF12429A),
                              ),
                            ),
                            child: const Text(
                              'Pastikan nomor yang anda masukan memiliki akun\ne-wallet OVO, Gopay, ShopeePay, Dana atau LinkAja.',
                              style: TextStyle(fontSize: 13),
                              textAlign: TextAlign.center,
                            ),
                          ),
                          const SizedBox(height: 5),

                          // send OTP button
                          Align(
                            alignment: Alignment.centerLeft,
                            child: Padding(
                              padding: const EdgeInsets.all(5),
                              child: Obx(
                                () => ElevatedButton(
                                  onPressed: auth.loading.value
                                      ? null
                                      : auth.sendOtp,
                                  style: ElevatedButton.styleFrom(
                                    backgroundColor: const Color(0xFF12429A),
                                    shape: RoundedRectangleBorder(
                                      borderRadius: BorderRadius.circular(8),
                                    ),
                                  ),
                                  child: Text(
                                    auth.loading.value
                                        ? 'Mengirim...'
                                        : 'Send Request OTP',
                                    style: const TextStyle(
                                      fontSize: 14,
                                      color: Colors.white,
                                    ),
                                  ),
                                ),
                              ),
                            ),
                          ),

                          const SizedBox(height: 16),
                          Align(
                            alignment: Alignment.centerLeft,
                            child: RichText(
                              text: const TextSpan(
                                text: 'Verifikasi ',
                                style: TextStyle(
                                  fontSize: 14,
                                  color: Colors.black87,
                                ),
                                children: [
                                  TextSpan(
                                    text: '*',
                                    style: TextStyle(color: Colors.red),
                                  ),
                                ],
                              ),
                            ),
                          ),
                          const SizedBox(height: 8),

                          // ===== OTP input (6 digit + paste) =====
                          TextField(
                            controller: auth.otpC,
                            keyboardType: TextInputType.number,
                            autofillHints: const [AutofillHints.oneTimeCode],
                            inputFormatters: [
                              FilteringTextInputFormatter.digitsOnly,
                              LengthLimitingTextInputFormatter(6),
                            ],
                            decoration: InputDecoration(
                              hintText: 'Masukan OTP',
                              fillColor: Colors.white,
                              filled: true,
                              contentPadding: const EdgeInsets.symmetric(
                                horizontal: 12,
                              ),
                              border: const OutlineInputBorder(),
                              suffixIcon: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  IconButton(
                                    tooltip: 'Tempel dari Clipboard',
                                    icon: const Icon(
                                      Icons.paste,
                                    ), // ini boleh const, karena tidak punya callback di konstruktor Icon
                                    onPressed: () async {
                                      final data = await Clipboard.getData(
                                        'text/plain',
                                      );
                                      final raw = data?.text ?? '';
                                      final code = raw.replaceAll(
                                        RegExp(r'\D'),
                                        '',
                                      );
                                      if (code.length == 6) {
                                        auth.otpC.text = code;
                                        setState(() {});
                                      } else {
                                        Get.snackbar(
                                          'Info',
                                          'Clipboard tidak berisi OTP 6 digit',
                                        );
                                      }
                                    },
                                  ),
                                  if (auth.otpC.text.isNotEmpty)
                                    IconButton(
                                      tooltip: 'Hapus',
                                      icon: const Icon(Icons.clear),
                                      onPressed: () {
                                        auth.otpC.clear();
                                        setState(() {});
                                      },
                                    ),
                                ],
                              ),
                            ),
                            onChanged: (_) => setState(() {}),
                          ),

                          const SizedBox(height: 20),

                          // verify button
                          Obx(
                            () => SizedBox(
                              width: double.infinity,
                              child: ElevatedButton(
                                onPressed: auth.loading.value || !_otpReady
                                    ? null
                                    : auth.verifyOtp,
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
                                  auth.loading.value
                                      ? 'Memeriksa...'
                                      : 'Berikutnya',
                                  style: const TextStyle(
                                    fontSize: 20,
                                    color: Colors.white,
                                  ),
                                ),
                              ),
                            ),
                          ),

                          const SizedBox(height: 10),
                          TextButton(
                            onPressed: () => Get.toNamed(AppRoutes.AUTHLOGIN),
                            child: const Text(
                              'Sudah memiliki akun.',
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
        ),
      ],
    );
  }
}
