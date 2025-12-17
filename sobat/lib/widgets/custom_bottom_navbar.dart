import 'package:flutter/material.dart';
import 'package:get/get.dart';
import '/configs/app_pages.dart';
import '/configs/app_routes.dart';

class CustomBottomNavBar extends StatelessWidget {
  final int currentIndex;
  final Function(int) onTap;
  final double height;
  final double iconSize; // 🔹 Tambahkan ukuran ikon

  const CustomBottomNavBar({
    Key? key,
    required this.currentIndex,
    required this.onTap,
    this.height = 70,
    this.iconSize = 28, // 🔹 Ukuran default icon
  }) : super(key: key);

  @override
  Widget build(BuildContext context) {
    return SizedBox(
      height: height,
      child: BottomNavigationBar(
        backgroundColor: Colors.transparent,
        elevation: 0,
        selectedItemColor: Colors.white,
        unselectedItemColor: Colors.white70,
        type: BottomNavigationBarType.fixed,
        currentIndex: currentIndex,
        onTap: onTap,
        items: [
          BottomNavigationBarItem(
            icon: IconButton(
              icon: const Icon(Icons.home, color: Colors.white),
              onPressed: () => Get.toNamed(AppRoutes.DASHBOARD),
            ),

            label: "Beranda",
          ),
          BottomNavigationBarItem(
            icon: IconButton(
              icon: const Icon(Icons.qr_code_scanner, color: Colors.white),
              onPressed: () => Get.toNamed(AppRoutes.VOUCHER),
            ),

            label: "Scan Voucher",
          ),
          BottomNavigationBarItem(
            icon: IconButton(
              icon: const Icon(Icons.storefront, color: Colors.white),
              onPressed: () => Get.toNamed(AppRoutes.CATALOG),
            ),

            label: "Katalog Produk",
          ),
        ],
      ),
    );
  }
}
