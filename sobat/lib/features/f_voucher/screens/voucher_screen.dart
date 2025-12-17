// features/f_voucher/screens/voucher_screen.dart
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:mobile_scanner/mobile_scanner.dart';
import '../controllers/voucher_controller.dart';
import '../../../widgets/voucher_scan_bottombar.dart';

class VoucherScreen extends StatefulWidget {
  const VoucherScreen({super.key});
  @override
  State<VoucherScreen> createState() => _VoucherScreenState();
}

class _VoucherScreenState extends State<VoucherScreen> {
  final controller = Get.find<VoucherController>();
  final MobileScannerController cameraController = MobileScannerController();
  String lastCode = '';

  bool _confirming = false;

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
            leading: IconButton(
              icon: const Icon(Icons.arrow_back, color: Colors.white),
              onPressed: () => Get.back(),
            ),
            title: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 3.0),
              child: Image.asset('assets/logo.png', height: 80),
            ),
            actions: [
              IconButton(
                icon: const Icon(Icons.flash_on, color: Colors.white, size: 28),
                onPressed: () => cameraController.toggleTorch(),
              ),
              IconButton(
                icon: const Icon(
                  Icons.flip_camera_android,
                  color: Colors.white,
                  size: 28,
                ),
                onPressed: () => cameraController.switchCamera(),
              ),
            ],
          ),
          backgroundColor: Colors.transparent,
          body: Container(
            decoration: BoxDecoration(
              color: Colors.white,
              borderRadius: BorderRadius.circular(20),
              boxShadow: [
                BoxShadow(
                  color: Colors.black12,
                  blurRadius: 10,
                  offset: const Offset(0, 4),
                ),
              ],
            ),
            padding: const EdgeInsets.all(16),
            child: Column(
              children: [
                Expanded(
                  child: ClipRRect(
                    borderRadius: const BorderRadius.vertical(
                      top: Radius.circular(20),
                    ),
                    child: MobileScanner(
                      controller: cameraController,
                      onDetect: (capture) async {
                        if (_confirming || controller.isProcessing.value)
                          return;
                        final codes = capture.barcodes
                            .map((b) => b.rawValue)
                            .whereType<String>();
                        for (final code in codes) {
                          if (code.isEmpty || code == lastCode) continue;

                          _confirming = true;
                          lastCode = code;
                          await cameraController.stop();

                          final ok = await _showConfirmDialog(context, code);
                          if (ok == true) {
                            final success = await controller.onDetect(code);
                            if (!success) {
                              // ❌ GAGAL → tetap di voucher screen dan lanjut scan lagi
                              lastCode = ''; // izinkan scan kode yang sama
                              await Future.delayed(
                                const Duration(milliseconds: 200),
                              );
                              await cameraController
                                  .start(); // "refresh" kamera
                            }
                            // kalau sukses, controller sudah navigate ke dashboard
                          } else {
                            // batal → lanjut scan lagi
                            lastCode = '';
                            await cameraController.start();
                          }

                          _confirming = false;
                          break;
                        }
                      },
                    ),
                  ),
                ),
              ],
            ),
          ),

          bottomNavigationBar: Obx(
            () => UploadQRBottomBar(
              isProcessing: controller.isProcessing.value,
              onSubmitCode: (code) async {
                // (opsional) minta konfirmasi dulu
                final ok = await _showConfirmDialog(context, code);
                if (ok != true) return false;
                // redeem manual
                return controller.manualRedeem(code);
              },
            ),
          ),
        ),
      ],
    );
  }

  Future<bool?> _showConfirmDialog(BuildContext context, String code) {
    return showDialog<bool>(
      context: context,
      barrierDismissible: false,
      builder: (_) => AlertDialog(
        title: const Text('Konfirmasi'),
        content: Text(
          'Apakah Anda yakin akan scan & redeem voucher berikut?\n',
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(false),
            child: const Text('Batal'),
          ),
          ElevatedButton(
            onPressed: () => Navigator.of(context).pop(true),
            child: const Text('Ya, Redeem'),
          ),
        ],
      ),
    );
  }
}
