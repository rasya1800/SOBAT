import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '../controllers/dashboard_setting_controller.dart';
import '/configs/app_routes.dart';
import '../controllers/dashboard_controller.dart';
import 'package:package_info_plus/package_info_plus.dart';

class DashboardSettingScreen extends GetView<DashboardSettingController> {
  const DashboardSettingScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: Color(0xFF12429A),
        leading: IconButton(
          icon: Icon(Icons.arrow_back, color: Colors.white),
          onPressed: () => Get.back(), // Navigasi balik
        ),
        title: Text(
          "PENGATURAN", // 📝 Ganti sesuai kebutuhan
          style: TextStyle(
            color: Colors.white,
            fontSize: 25,
            fontWeight: FontWeight.bold,
          ),
        ),
        actions: [
          Padding(
            padding: const EdgeInsets.only(top: 8.0, right: 4.0),
            child: Row(children: [
              ],
            ),
          ),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          // header profile
          Obx(
            () => Card(
              shape: RoundedRectangleBorder(
                borderRadius: BorderRadius.circular(16),
              ),
              child: ListTile(
                leading: CircleAvatar(
                  radius: 24,
                  backgroundColor: const Color(0xFF12429A),
                  child: Text(
                    controller.initials,
                    style: const TextStyle(
                      color: Colors.white,
                      fontWeight: FontWeight.bold,
                    ),
                  ),
                ),
                title: Text(
                  controller.nama.isEmpty ? 'Pengguna' : controller.nama.value,
                  style: const TextStyle(fontWeight: FontWeight.w700),
                ),
                subtitle: Text(controller.maskedPhone),
                trailing: TextButton(
                  onPressed: controller.openProfileWithPin, // cek PIN dulu
                  child: const Text('Ubah Profil'),
                ),
              ),
            ),
          ),

          const SizedBox(height: 12),
          _sectionTitle('Informasi'),
          _tile(
            icon: Icons.description_outlined,
            text: 'Syarat & Ketentuan',
            onTap: () => Get.toNamed(AppRoutes.TNC),
          ),
          _tile(
            icon: Icons.privacy_tip_outlined,
            text: 'Kebijakan Privasi',
            onTap: () => Get.toNamed(AppRoutes.PRIVACY),
          ),
          _tile(
            icon: Icons.question_answer_outlined,
            text: 'Pertanyaan Umum',
            onTap: () => Get.toNamed(AppRoutes.FAQ),
          ),
          _tile(
            icon: Icons.info_outline,
            text: 'Tentang Kami',
            onTap: () => Get.toNamed(AppRoutes.ABOUTUS),
          ),

          const SizedBox(height: 16),
          _sectionTitle('Keamanan'),
          // _tile(
          //   icon: Icons.delete_forever_outlined,
          //   text: 'Hapus Akun',
          //   color: Colors.red,
          //   onTap: controller.deleteAccount,
          // ),
          _tile(
            icon: Icons.logout,
            text: 'Keluar Akun',
            onTap: controller.logout,
          ),
          const SizedBox(height: 16),
          FutureBuilder<PackageInfo>(
            future: PackageInfo.fromPlatform(),
            builder: (context, snap) {
              if (snap.connectionState == ConnectionState.waiting) {
                return const SizedBox(
                  height: 28,
                ); // spacer agar tata letak konsisten
              }
              if (snap.hasError || !snap.hasData) {
                // Jangan kosongkan total agar tetap terlihat area footer
                return const SizedBox(height: 28);
              }

              final info = snap.data!;
              return Padding(
                padding: const EdgeInsets.only(right: 8, bottom: 12, top: 6),
                child: Align(
                  alignment: Alignment.centerRight,
                  child: Text(
                    'Version ${info.version}',
                    style: const TextStyle(fontSize: 10, color: Colors.black),
                  ),
                ),
              );
            },
          ),
          const SizedBox(
            height: 8,
          ), // beri ruang agar tidak “nempel” tepi bawah
        ],
      ),
    );
  }

  Widget _sectionTitle(String t) => Padding(
    padding: const EdgeInsets.only(left: 4, bottom: 8, top: 4),
    child: Text(
      t,
      style: const TextStyle(
        fontWeight: FontWeight.bold,
        color: Colors.black54,
      ),
    ),
  );

  Widget _tile({
    required IconData icon,
    required String text,
    VoidCallback? onTap,
    Color? color,
  }) {
    return Card(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      child: ListTile(
        leading: Icon(icon, color: color ?? const Color(0xFF12429A)),
        title: Text(text),
        trailing: const Icon(Icons.chevron_right),
        onTap: onTap,
      ),
    );
  }
}
