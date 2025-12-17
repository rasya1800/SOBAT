// File: lib/widgets/upload_qr_bottom_bar.dart
import 'package:flutter/material.dart';

class PoinProfileBottombar extends StatelessWidget {
  final VoidCallback onUpload;

  const PoinProfileBottombar({Key? key, required this.onUpload})
    : super(key: key);

  @override
  Widget build(BuildContext context) {
    return BottomAppBar(
      shape: const CircularNotchedRectangle(),
      color: Colors.transparent,
      elevation: 8,
      child: SizedBox(
        height: 65,
        child: Center(
          child: ElevatedButton.icon(
            onPressed: onUpload,
            icon: const Icon(Icons.card_giftcard),
            label: const Text("Riwayat"),
            style: ElevatedButton.styleFrom(
              backgroundColor: Colors.transparent,
              foregroundColor: Colors.white,
              padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 12),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(30),
              ),
            ),
          ),
        ),
      ),
    );
  }
}
