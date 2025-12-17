// lib/widgets/upload_qr_bottom_bar.dart
import 'package:flutter/material.dart';

class UploadQRBottomBar extends StatelessWidget {
  /// Callback untuk submit kode manual. Return true jika sukses.
  final Future<bool> Function(String code) onSubmitCode;

  /// Untuk disabled tombol saat proses.
  final bool isProcessing;

  const UploadQRBottomBar({
    Key? key,
    required this.onSubmitCode,
    this.isProcessing = false,
  }) : super(key: key);

  @override
  Widget build(BuildContext context) {
    return BottomAppBar(
      color: Colors.transparent,
      elevation: 8,
      child: SizedBox(
        height: 72,
        child: Center(
          child: ElevatedButton.icon(
            onPressed: isProcessing
                ? null
                : () async {
                    final code = await _askCode(context);
                    if (code == null) return; // batal
                    await onSubmitCode(code);
                  },
            icon: const Icon(Icons.edit),
            label: const Text("Masukkan Kode Voucher"),
            style: ElevatedButton.styleFrom(
              padding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(30),
              ),
            ),
          ),
        ),
      ),
    );
  }

  Future<String?> _askCode(BuildContext context) {
    final c = TextEditingController();
    return showDialog<String>(
      context: context,
      barrierDismissible: false,
      builder: (_) => AlertDialog(
        title: const Text('Redeem Voucher'),
        content: TextField(
          controller: c,
          autofocus: true,
          decoration: const InputDecoration(
            labelText: 'Kode Voucher',
            hintText: 'Mis. ABCD-1234-XYZ',
            border: OutlineInputBorder(),
          ),
        ),
        actions: [
          TextButton(
            onPressed: () => Navigator.of(context).pop(null),
            child: const Text('Batal'),
          ),
          ElevatedButton(
            onPressed: () {
              final v = c.text.trim();
              if (v.isEmpty) return;
              Navigator.of(context).pop(v);
            },
            child: const Text('Redeem'),
          ),
        ],
      ),
    );
  }
}
