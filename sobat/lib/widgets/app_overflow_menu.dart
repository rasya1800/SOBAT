import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../features/f_dashboard/controllers/dashboard_controller.dart';
import '../configs/app_routes.dart';
import '/../widgets/logginbanner.dart';

class AppOverflowMenu {
  final DashboardController controller =
      Get.find<DashboardController>(); // <— penting
  static void show(BuildContext context) {
    Get.bottomSheet(
      SafeArea(
        child: Container(
          decoration: const BoxDecoration(
            color: Colors.white,
            borderRadius: BorderRadius.vertical(top: Radius.circular(16)),
          ),
          padding: const EdgeInsets.symmetric(vertical: 8),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              _header('Pengaturan Akun'),
              _tile(
                icon: Icons.person_outline,
                label: 'Ubah Profil',
                onTap: () =>
                    Get.toNamed(AppRoutes.DASHBOARD), // ganti rute sesuai app
              ),

              const Divider(height: 12),
              _section('Informasi'),
              _tile(
                icon: Icons.gavel_outlined,
                label: 'Syarat & Ketentuan',
                onTap: () => Get.toNamed(AppRoutes.DASHBOARD),
              ),
              _tile(
                icon: Icons.privacy_tip_outlined,
                label: 'Kebijakan Privasi',
                onTap: () => Get.toNamed(AppRoutes.DASHBOARD),
              ),
              _tile(
                icon: Icons.help_outline,
                label: 'Pertanyaan Umum',
                onTap: () => Get.toNamed(AppRoutes.DASHBOARD),
              ),
              _tile(
                icon: Icons.info_outline,
                label: 'Tentang Kami',
                onTap: () => Get.toNamed(AppRoutes.DASHBOARD),
              ),

              const SizedBox(height: 8),
              _tile(
                icon: Icons.delete_forever_outlined,
                label: 'Hapus Akun',
                danger: true,
                onTap: () async {
                  final ok = await _confirm(
                    title: 'Hapus Akun?',
                    message:
                        'Aksi ini akan menghapus akun dan data terkait. Lanjutkan?',
                  );
                  if (ok) {
                    // TODO: panggil API hapus akunmu di sini
                    Get.back(); // tutup sheet
                    Get.snackbar(
                      'Info',
                      'Fitur hapus akun belum diimplementasi',
                    );
                  }
                },
              ),
              _tile(
                icon: Icons.logout,
                label: 'Keluar Akun',
                danger: true,
                onTap: () async {
                  final ok = await _confirm(
                    title: 'Keluar Akun?',
                    message: 'Anda akan keluar dari aplikasi.',
                  );
                  if (ok) {
                    try {
                      if (Get.isRegistered<DashboardController>()) {
                        await Get.find<DashboardController>().logout();
                      } else {
                        // fallback ke rute login bila controller belum ada
                        Get.offAllNamed(AppRoutes.AUTH);
                      }
                    } catch (_) {
                      Get.offAllNamed(AppRoutes.AUTH);
                    }
                  }
                },
              ),
              const SizedBox(height: 8),
            ],
          ),
        ),
      ),
      isScrollControlled: true,
      backgroundColor: Colors.transparent,
    );
  }

  // --- Widgets kecil ---

  static Widget _header(String text) => Padding(
    padding: const EdgeInsets.fromLTRB(16, 4, 16, 8),
    child: Text(
      text,
      style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 16),
    ),
  );

  static Widget _section(String text) => Padding(
    padding: const EdgeInsets.fromLTRB(16, 8, 16, 4),
    child: Text(
      text,
      style: TextStyle(
        color: Colors.black.withOpacity(.55),
        fontWeight: FontWeight.w600,
      ),
    ),
  );

  static Widget _tile({
    required IconData icon,
    required String label,
    required VoidCallback onTap,
    bool danger = false,
  }) {
    final color = danger ? Colors.red : const Color(0xFF12429A);
    return ListTile(
      leading: CircleAvatar(
        radius: 18,
        backgroundColor: color.withOpacity(.1),
        child: Icon(icon, color: color),
      ),
      title: Text(
        label,
        style: TextStyle(
          fontWeight: FontWeight.w600,
          color: danger ? Colors.red : Colors.black87,
        ),
      ),
      onTap: onTap,
      dense: true,
      horizontalTitleGap: 12,
    );
  }

  static Future<bool> _confirm({
    required String title,
    required String message,
  }) async {
    final result = await Get.dialog<bool>(
      AlertDialog(
        title: Text(title),
        content: Text(message),
        actions: [
          TextButton(
            onPressed: () => Get.back(result: false),
            child: const Text('Batal'),
          ),
          ElevatedButton(
            onPressed: () => Get.back(result: true),
            child: const Text('Ya'),
          ),
        ],
      ),
      barrierDismissible: true,
    );
    return result == true;
  }
}
