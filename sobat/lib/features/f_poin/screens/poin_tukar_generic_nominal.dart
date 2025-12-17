import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/poin_tukar_controller.dart';

class PoinTukarGenericNominal extends StatelessWidget {
  final PoinTukarController controller;
  const PoinTukarGenericNominal({super.key, required this.controller});

  @override
  Widget build(BuildContext context) {
    return Obx(() {
      final tp = controller.totalPoint.value;
      final sel = controller.selectedOption.value;
      final options = controller.currentOptions; // <- ikut provider aktif

      if (options.isEmpty) {
        return const Padding(
          padding: EdgeInsets.all(8),
          child: Text('Belum ada nominal untuk provider ini.'),
        );
      }

      return GridView.builder(
        physics: const NeverScrollableScrollPhysics(),
        shrinkWrap: true,
        itemCount: options.length,
        gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
          crossAxisCount: 2,
          mainAxisSpacing: 12,
          crossAxisSpacing: 12,
          childAspectRatio: 1.9,
        ),
        itemBuilder: (_, i) {
          final opt = options[i];
          final isSelected = sel == opt;
          final can = tp >= opt.cost;

          final borderColor = isSelected
              ? const Color(0xFF12429A)
              : (can ? Colors.grey.shade300 : Colors.grey.shade200);
          final bg = can ? Colors.white : Colors.grey.shade100;
          final textColor = can ? Colors.black : Colors.black38;

          return InkWell(
            onTap: can ? () => controller.pickOption(opt) : null,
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
              padding: const EdgeInsets.all(12),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    controller.formatRupiah(opt.amount),
                    style: TextStyle(
                      fontWeight: FontWeight.w700,
                      color: textColor,
                    ),
                  ),
                  const Spacer(),
                  Text(
                    '${opt.cost} poin',
                    style: TextStyle(
                      color: textColor.withOpacity(0.7),
                      fontSize: 12,
                    ),
                  ),
                ],
              ),
            ),
          );
        },
      );
    });
  }
}
