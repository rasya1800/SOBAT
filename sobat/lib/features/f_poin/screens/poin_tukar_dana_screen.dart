// lib/features/f_poin/screens/poin_tukar_gopay_screen.dart
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:get/get.dart';
import '../../f_poin/controllers/poin_tukar_controller.dart';
import 'package:sobat/constants/constant.dart'; // sesuaikan
import 'package:sobat/widgets/pin_verif_service.dart'; // sesuaikan

class PoinTukarDana extends StatelessWidget {
  const PoinTukarDana({super.key, required this.controller});
  final PoinTukarController controller;

  // ⬇️ tambahkan baris ini
  PinVerificationService get _pinService =>
      Get.put(PinVerificationService(apiBase: AppConstants.apiUrl));

  @override
  Widget build(BuildContext context) {
    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        // ===== Nomor tujuan =====
        const Text(
          'Nomor tujuan Dana',
          style: TextStyle(fontWeight: FontWeight.w700),
        ),
        const SizedBox(height: 8),
        Row(
          children: [
            Container(
              padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 12),
              decoration: BoxDecoration(
                color: Colors.grey.shade200,
                borderRadius: BorderRadius.circular(12),
                border: Border.all(color: Colors.grey.shade300),
              ),
              child: const Text(
                '+62',
                style: TextStyle(fontWeight: FontWeight.w600),
              ),
            ),
            const SizedBox(width: 8),
            Expanded(
              child: TextField(
                controller: controller.phoneC,
                keyboardType: TextInputType.phone,
                inputFormatters: [
                  FilteringTextInputFormatter.digitsOnly,
                  LengthLimitingTextInputFormatter(13),
                ],
                decoration: InputDecoration(
                  hintText: '8xxxxxxxxxx',
                  filled: true,
                  fillColor: Colors.white,
                  contentPadding: const EdgeInsets.symmetric(
                    horizontal: 12,
                    vertical: 12,
                  ),
                  border: OutlineInputBorder(
                    borderRadius: BorderRadius.circular(12),
                    borderSide: BorderSide(color: Colors.grey.shade300),
                  ),
                ),
                onChanged: (_) => controller.updateWalletPhoneValid(),
              ),
            ),
          ],
        ),
        const SizedBox(height: 10),

        // error nomor e-wallet (jika ada)
        Obx(() {
          final err = controller.walletError.value;
          if (err == null) return const SizedBox.shrink();
          return Text(
            err,
            style: const TextStyle(color: Colors.red, fontSize: 12.5),
          );
        }),
        const SizedBox(height: 16),

        // ===== Pilih nominal (dari produk GoPay yang sudah di-fetch) =====
        // ===== Pilih nominal (dari produk GoPay yang sudah di-fetch) =====
        const Text(
          'Pilih nominal',
          style: TextStyle(fontWeight: FontWeight.w700),
        ),
        const SizedBox(height: 10),

        Obx(() {
          // 🔸 BACA Rx DI SINI (saat Obx berjalan), BUKAN di dalam LayoutBuilder
          final tp = controller.totalPoint.value;
          final sel = controller.selectedOption.value;
          final list = controller.currentOptions;
          final phoneOk = controller.isWalletPhoneValid; // ← dipindah ke sini

          if (list.isEmpty) {
            return Container(
              width: double.infinity,
              padding: const EdgeInsets.all(12),
              decoration: BoxDecoration(
                color: Colors.white,
                border: Border.all(color: Colors.grey.shade300),
                borderRadius: BorderRadius.circular(12),
              ),
              child: const Text('Tidak ada nominal tersedia untuk saat ini.'),
            );
          }

          return LayoutBuilder(
            builder: (context, constraints) {
              const spacing = 12.0;
              final maxW = constraints.maxWidth;

              int cols;
              if (maxW >= 900) {
                cols = 4;
              } else if (maxW >= 600) {
                cols = 3;
              } else {
                cols = 2;
              }

              const tileHeight = 88.0;
              final tileWidth = (maxW - (cols - 1) * spacing) / cols;
              final ratio = tileWidth / tileHeight;

              return GridView.builder(
                physics: const NeverScrollableScrollPhysics(),
                shrinkWrap: true,
                itemCount: list.length,
                gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
                  crossAxisCount: cols,
                  mainAxisSpacing: spacing,
                  crossAxisSpacing: spacing,
                  childAspectRatio: ratio,
                ),
                itemBuilder: (_, i) {
                  final opt = list[i];
                  final isSelected = sel == opt;

                  // sekarang phoneOk sudah reaktif karena dibaca di atas
                  final canTap = tp >= opt.cost && phoneOk;

                  final borderColor = isSelected
                      ? const Color(0xFF12429A)
                      : (canTap ? Colors.grey.shade300 : Colors.grey.shade200);
                  final bg = canTap ? Colors.white : Colors.grey.shade100;
                  final txtColor = canTap ? Colors.black : Colors.black38;

                  return InkWell(
                    onTap: canTap ? () => controller.pickOption(opt) : null,
                    borderRadius: BorderRadius.circular(14),
                    child: AnimatedContainer(
                      duration: const Duration(milliseconds: 150),
                      decoration: BoxDecoration(
                        color: bg,
                        borderRadius: BorderRadius.circular(14),
                        border: Border.all(
                          color: borderColor,
                          width: isSelected ? 2 : 1,
                        ),
                        boxShadow: [
                          if (isSelected)
                            BoxShadow(
                              color: const Color(0xFF12429A).withOpacity(0.15),
                              blurRadius: 8,
                              offset: const Offset(0, 4),
                            ),
                        ],
                      ),
                      padding: const EdgeInsets.symmetric(
                        horizontal: 12,
                        vertical: 10,
                      ),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            controller.formatRupiah(opt.amount),
                            style: TextStyle(
                              fontWeight: FontWeight.w700,
                              color: txtColor,
                            ),
                          ),
                          const Spacer(),
                          Text(
                            opt.name ??
                                'kosong', // atau opt.name kalau sudah ada di model
                            style: TextStyle(
                              fontSize: 12,
                              fontWeight: FontWeight.w600,
                              color: txtColor,
                            ),
                          ),
                          Text(
                            '${opt.cost} poin',
                            style: TextStyle(
                              color: txtColor.withOpacity(0.7),
                              fontSize: 12,
                            ),
                          ),
                        ],
                      ),
                    ),
                  );
                },
              );
            },
          );
        }),

        const SizedBox(height: 16),

        // ===== Tombol Tukar Poin (pakai isAdditionalInputValid) =====
        Obx(() {
          final hasProvider = controller.selectedProvider.value != null;
          final hasOption = controller.selectedOption.value != null;
          final enough = controller.enoughPoint;
          final extraValid =
              controller.isAdditionalInputValid; // nomor GoPay valid
          final loading = controller.isLoading.value;

          String? reason;
          if (!hasProvider) {
            reason = 'Pilih tujuan penukaran terlebih dahulu.';
          } else if (!extraValid) {
            reason = controller.walletError.value ?? 'Lengkapi nomor GoPay.';
          } else if (!hasOption) {
            reason = 'Pilih nominal top up.';
          } else if (!enough) {
            reason = 'Poin kamu belum mencukupi.';
          }

          final enable =
              hasProvider && hasOption && enough && extraValid && !loading;

          return Column(
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              SizedBox(
                width: double.infinity,
                child: ElevatedButton(
                  onPressed: enable ? () => _confirmThenRedeem(context) : null,
                  style: ElevatedButton.styleFrom(
                    backgroundColor: const Color(0xFF12429A),
                    disabledBackgroundColor: Colors.grey.shade300,
                    disabledForegroundColor: Colors.grey.shade600,
                    shape: RoundedRectangleBorder(
                      borderRadius: BorderRadius.circular(24),
                    ),
                    padding: const EdgeInsets.symmetric(vertical: 14),
                  ),
                  child: loading
                      ? const SizedBox(
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(
                            color: Colors.white,
                            strokeWidth: 2,
                          ),
                        )
                      : const Text(
                          'TUKAR POIN',
                          style: TextStyle(
                            color: Colors.white,
                            fontWeight: FontWeight.w600,
                          ),
                        ),
                ),
              ),
              if (reason != null) ...[
                const SizedBox(height: 8),
                Text(
                  reason,
                  textAlign: TextAlign.center,
                  style: TextStyle(fontSize: 12.5, color: Colors.red.shade700),
                ),
              ],
            ],
          );
        }),
      ],
    );
  }

  Future<void> _confirmThenRedeem(BuildContext context) async {
    final ok = await showDialog<bool>(
      context: context,
      builder: (_) => AlertDialog(
        title: const Text('Konfirmasi'),
        content: Obx(() {
          final p = controller.providerLabel;
          final o = controller.selectedOption.value!;
          return Text(
            'Tukar ${o.cost} poin menjadi ${controller.formatRupiah(o.amount)} melalui $p?',
          );
        }),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: const Text('Batal'),
          ),
          ElevatedButton(
            onPressed: () => Navigator.pop(context, true),
            child: const Text('Ya, Tukar'),
          ),
        ],
      ),
    );

    if (ok == true) {
      final pinOk = await _pinService.requestAndVerifyPin();
      if (!pinOk) return; // batal / salah / terblokir → stop
      await controller.submitRedeem();
    }
  }
}
