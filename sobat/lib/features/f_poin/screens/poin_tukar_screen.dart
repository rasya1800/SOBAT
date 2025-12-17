import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:intl/intl.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_generic_nominal.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_gopay_screen.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_ovo_screen.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_dana_screen.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_pulsa_screen.dart';
import 'package:sobat/features/f_poin/screens/poin_tukar_shopeepay_screen.dart';
import '../controllers/poin_tukar_controller.dart';

class PoinTukarScreen extends StatelessWidget {
  PoinTukarScreen({super.key});
  final PoinTukarController controller = Get.find<PoinTukarController>();

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back, color: Colors.white),
          onPressed: () => Get.back(),
        ),
        title: const Text(
          'TUKAR POIN',
          style: TextStyle(
            color: Colors.white,
            fontSize: 20,
            fontWeight: FontWeight.bold,
          ),
        ),
      ),
      body: RefreshIndicator(
        onRefresh: controller.refresh,
        child: Stack(
          children: [
            // background (opsional)
            Positioned.fill(child: Container(color: Colors.grey.shade100)),
            SingleChildScrollView(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 24),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  // ===== Header Total Poin =====
                  Container(
                    width: double.infinity,
                    padding: const EdgeInsets.all(16),
                    decoration: BoxDecoration(
                      color: const Color(0xFF12429A),
                      borderRadius: BorderRadius.circular(16),
                    ),
                    child: Obx(() {
                      final pt = controller.totalPoint.value;
                      final eq = NumberFormat.currency(
                        locale: 'id_ID',
                        symbol: 'Rp ',
                        decimalDigits: 0,
                      ).format(controller.rupiahEquivalent);
                      return Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Container(
                            padding: const EdgeInsets.symmetric(
                              horizontal: 10,
                              vertical: 6,
                            ),
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(20),
                            ),
                            child: const Text(
                              'Point Saya',
                              style: TextStyle(
                                color: Color(0xFF12429A),
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                          const SizedBox(height: 8),
                          Text(
                            '$pt Poin',
                            style: const TextStyle(
                              color: Colors.white,
                              fontSize: 28,
                              fontWeight: FontWeight.bold,
                            ),
                          ),
                          const SizedBox(height: 4),
                          Text(
                            'Setara $eq',
                            style: const TextStyle(color: Colors.white70),
                          ),
                        ],
                      );
                    }),
                  ),

                  const SizedBox(height: 20),

                  // ===== Tujuan Penukaran =====
                  const Text(
                    'Pilih Tujuan Penukaran:',
                    style: TextStyle(fontWeight: FontWeight.w700),
                  ),
                  const SizedBox(height: 10),

                  // ⬇️ ganti Wrap lama dengan ini
                  providerListFullWidth(controller),

                  const SizedBox(height: 16),

                  // ===== Grid nominal =====
                  // ===== Panel nominal per provider =====
                  Obx(() {
                    final p = controller.selectedProvider.value;
                    if (p == null) {
                      return const Padding(
                        padding: EdgeInsets.all(8),
                        child: Text('Pilih tujuan penukaran terlebih dahulu.'),
                      );
                    }

                    switch (p) {
                      case RedeemProvider.pulsa:
                        return PoinTukarPulsa(controller: controller);
                      case RedeemProvider.gopay:
                        return PoinTukarGopay(controller: controller); // ⬅️ ini
                      case RedeemProvider.ovo:
                        return PoinTukarOvo(controller: controller); // ⬅️ ini
                      case RedeemProvider.dana:
                        return PoinTukarDana(controller: controller); // ⬅️ ini
                      case RedeemProvider.shopeepay:
                        return PoinTukarShopeepay(
                          controller: controller,
                        ); // ⬅️ ini
                      // 🔹 Provider lain: pakai grid generik
                      // return PoinTukarGenericNominal(controller: controller);
                    }
                  }),
                  const SizedBox(height: 16),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  // ---------- Provider list full-width ----------
  Widget providerListFullWidth(PoinTukarController c) {
    return LayoutBuilder(
      builder: (context, constraints) {
        final maxW = constraints.maxWidth;
        const spacing = 10.0;

        return Obx(
          () => Column(
            children: [
              _providerButton(c, RedeemProvider.pulsa, 'Pulsa', maxW),
              const SizedBox(height: spacing),
              _providerButton(c, RedeemProvider.gopay, 'Gopay', maxW),
              const SizedBox(height: spacing),
              _providerButton(c, RedeemProvider.ovo, 'OVO', maxW),
              const SizedBox(height: spacing),
              _providerButton(c, RedeemProvider.dana, 'DANA', maxW),
              const SizedBox(height: spacing),
              _providerButton(c, RedeemProvider.shopeepay, 'Shopee-Pay', maxW),
            ],
          ),
        );
      },
    );
  }

  // ---------- Tombol provider (full-width + logo seragam) ----------
  Widget _providerButton(
    PoinTukarController c,
    RedeemProvider p,
    String label,
    double width,
  ) {
    final selected = c.selectedProvider.value == p;
    final logo = _logoFor(p);

    return SizedBox(
      width: width,
      height: 48, // tinggi seragam
      child: Material(
        color: Colors.white,
        elevation: selected ? 2 : 0,
        shape: StadiumBorder(
          side: BorderSide(
            color: selected ? const Color(0xFF12429A) : Colors.grey.shade300,
            width: 1.2,
          ),
        ),
        child: InkWell(
          onTap: () => c.pickProvider(p),
          customBorder: const StadiumBorder(),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 16),
            child: Row(
              children: [
                if (logo != null) ...[
                  _brandLogo(logo), // ⬅️ logo 24×24 seragam
                  const SizedBox(width: 30),
                ],
                Expanded(
                  child: Text(
                    label,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: TextStyle(
                      color: selected
                          ? const Color(0xFF12429A)
                          : Colors.black87,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
                if (selected)
                  const Icon(Icons.check, size: 18, color: Color(0xFF12429A)),
              ],
            ),
          ),
        ),
      ),
    );
  }

  // ---------- Logo seragam 24×24 (tetap jaga rasio) ----------
  Widget _brandLogo(String assetPath) {
    return SizedBox(
      width: 50,
      height: 50,
      child: FittedBox(
        fit: BoxFit.contain,
        child: Image.asset(assetPath, filterQuality: FilterQuality.medium),
      ),
    );
  }

  // ---------- Pemetaan asset logo ----------
  String? _logoFor(RedeemProvider p) {
    switch (p) {
      case RedeemProvider.gopay:
        return 'assets/tukar/gopay.png';
      case RedeemProvider.ovo:
        return 'assets/tukar/ovo.png';
      case RedeemProvider.dana:
        return 'assets/tukar/dana.png';
      case RedeemProvider.pulsa:
        return 'assets/tukar/operator.png';
      case RedeemProvider.shopeepay:
        return 'assets/tukar/shopee.png';
      default:
        return null; // tanpa logo
    }
  }
}
