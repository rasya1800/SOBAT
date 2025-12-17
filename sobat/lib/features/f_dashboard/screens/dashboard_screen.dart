import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:smooth_page_indicator/smooth_page_indicator.dart';
import '../controllers/dashboard_controller.dart';
import '../controllers/dashboard_setting_controller.dart';
import '/../widgets/custom_bottom_navbar.dart';
import '/configs/app_routes.dart';
import '/../widgets/logginbanner.dart';
import 'package:sobat/widgets/app_overflow_menu.dart';
import 'package:sobat/widgets/refresh_wrapper.dart'; // sesuaikan
import 'package:flutter_svg/flutter_svg.dart';
import 'package:sobat/features/f_profile/models/profile_region_model.dart'; // <-- penting

class DashboardScreen extends GetView<DashboardController> {
  final PageController _pageController = PageController();
  final DashboardSettingController settingcontroller =
      DashboardSettingController();

  @override
  Widget build(BuildContext context) {
    return Obx(
      () => Stack(
        children: [
          Positioned.fill(
            child: Image.asset(
              'assets/bg_main.png',
              fit: BoxFit.fill, // ⬅️ Ukuran asli
            ),
          ),

          // ✅ Scaffold harus di sini
          Scaffold(
            backgroundColor: Colors.transparent,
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
                          // SizedBox(
                          //   height: 40,
                          //   width: 40,
                          //   child: Icon(
                          //     Icons.chat,
                          //     color: Colors.white,
                          //     size: 28,
                          //   ),
                          // ),
                          SizedBox(width: 8),
                          SizedBox(
                            height: 40,
                            width: 40,
                            child: IconButton(
                              icon: const Icon(
                                Icons.menu,
                                color: Colors.white,
                                size: 28,
                              ),
                              onPressed: () {
                                // kalau mau bawa data nomor hp/profil:
                                // Get.toNamed(AppRoutes.ACCOUNT_SETTINGS, arguments: {
                                //   'noHp': controller.noHp.value,
                                //   'profile': controller.profile.value,
                                // });

                                Get.toNamed(AppRoutes.DASHBOARD_SETTING);
                              },
                            ),
                          ),
                          SizedBox(width: 8),
                        ],
                      ),
                    ),
                  ],
                ),
              ],
            ),

            body: RefreshIndicator(
              onRefresh: controller
                  .refreshDashboard, // atau controller.refreshDashboard
              child: Container(
                color: Colors.transparent,
                padding: const EdgeInsets.all(15),
                child: Column(
                  children: [
                    Expanded(
                      child: ListView(
                        padding: const EdgeInsets.all(15),
                        children: [
                          Container(
                            decoration: BoxDecoration(
                              color: Colors.white,
                              borderRadius: BorderRadius.circular(20),
                              boxShadow: [
                                BoxShadow(
                                  color: Colors.black.withOpacity(0.1),
                                  blurRadius: 8,
                                  offset: Offset(0, 3),
                                ),
                              ],
                            ),
                            padding: const EdgeInsets.all(
                              12,
                            ), // Padding dalam container luar
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Container(
                                  decoration: BoxDecoration(
                                    color: Colors.white,
                                    borderRadius: BorderRadius.circular(20),
                                  ),
                                  padding: const EdgeInsets.all(12),
                                  child: Container(
                                    decoration: BoxDecoration(
                                      color: controller.isLoggedIn.value
                                          ? Colors.transparent
                                          : Colors.yellow[100],
                                      borderRadius: BorderRadius.circular(15),
                                      boxShadow: [
                                        BoxShadow(
                                          color: const Color.fromARGB(
                                            255,
                                            58,
                                            58,
                                            58,
                                          ).withOpacity(0.2),
                                          blurRadius: 5,
                                          offset: Offset(0, 2),
                                        ),
                                      ],
                                    ),
                                    padding: const EdgeInsets.all(8),
                                    child: controller.isLoggedIn.value
                                        ? ProfileBanner(
                                            name: controller.nama,
                                            phone: controller.telp,
                                            // onTap: settingcontroller
                                            //     .openProfileWithPin, // ✅ tambahkan ini
                                          )
                                        : Row(
                                            children: [
                                              const Expanded(
                                                child: Text(
                                                  'Segera hubungkan akun Anda...',
                                                ),
                                              ),
                                              TextButton(
                                                onPressed: () =>
                                                    Get.offAllNamed(
                                                      AppRoutes.AUTHLOGIN,
                                                    ),
                                                child: const Text(
                                                  'Daftar / Masuk',
                                                ),
                                              ),
                                            ],
                                          ),
                                  ),
                                ),

                                SizedBox(height: 15),

                                // 🔹 Container Menu Button
                                Container(
                                  decoration: BoxDecoration(
                                    color: Colors.white,
                                    borderRadius: BorderRadius.circular(15),
                                  ),
                                  child: Row(
                                    mainAxisAlignment:
                                        MainAxisAlignment.spaceAround,
                                    children: [
                                      GestureDetector(
                                        onTap: () =>
                                            Get.toNamed(AppRoutes.POIN),
                                        child: Container(
                                          padding: EdgeInsets.symmetric(
                                            horizontal: 3,
                                            vertical: 3,
                                          ),
                                          decoration: BoxDecoration(
                                            color: Colors.grey[200],
                                            borderRadius: BorderRadius.circular(
                                              12,
                                            ),
                                          ),
                                          child: Row(
                                            mainAxisSize: MainAxisSize.min,
                                            children: [
                                              Container(
                                                decoration: BoxDecoration(
                                                  shape: BoxShape.circle,
                                                ),
                                                child: Image.asset(
                                                  'assets/coin.png',
                                                  width: 40,
                                                  height: 40,
                                                ),
                                              ),
                                              SizedBox(width: 5),
                                              Obx(
                                                () => Text(
                                                  "${controller.poin.value}",
                                                  style: const TextStyle(
                                                    fontWeight: FontWeight.bold,
                                                    fontSize: 16,
                                                  ),
                                                ),
                                              ),
                                              SizedBox(width: 10),
                                            ],
                                          ),
                                        ),
                                      ),

                                      _menuButton(Icons.add, "Tambah Poin", () {
                                        Get.toNamed(AppRoutes.VOUCHER);
                                      }),
                                      _menuButton(
                                        Icons.card_giftcard,
                                        "Tukar Poin",
                                        () {
                                          Get.toNamed(AppRoutes.POINTUKAR);
                                        },
                                      ),
                                      _menuButton(Icons.history, "Riwayat", () {
                                        Get.toNamed(AppRoutes.POINHISTORY);
                                      }),
                                    ],
                                  ),
                                ),
                              ],
                            ),
                          ),

                          Container(
                            decoration: BoxDecoration(
                              borderRadius: BorderRadius.circular(15),
                              color: Colors.transparent,
                            ),
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                // 🔹 Judul "Promo"
                                Padding(
                                  padding: const EdgeInsets.only(
                                    left: 12.0,
                                    top: 12.0,
                                  ),
                                  child: Text(
                                    'Promo',
                                    style: TextStyle(
                                      fontSize: 20,
                                      fontWeight: FontWeight.bold,
                                    ),
                                  ),
                                ),

                                SizedBox(
                                  height: 180,
                                  child: Obx(() {
                                    if (controller.isLoadingPromo.value) {
                                      return const Center(
                                        child: CircularProgressIndicator(),
                                      );
                                    }
                                    final list = controller.promos;
                                    if (list.isEmpty) {
                                      return Center(
                                        child: Text(
                                          controller.promoError.value != null
                                              ? 'Gagal memuat promo'
                                              : 'Belum ada promo',
                                          style: const TextStyle(
                                            color: Colors.grey,
                                          ),
                                        ),
                                      );
                                    }
                                    return PageView.builder(
                                      controller:
                                          controller.promoPageController,
                                      itemCount: list.length,
                                      itemBuilder: (_, index) {
                                        final item = list[index];
                                        final bytes = item.bytes;
                                        return Padding(
                                          padding: const EdgeInsets.symmetric(
                                            horizontal: 8,
                                            vertical: 8,
                                          ),
                                          child: ClipRRect(
                                            borderRadius: BorderRadius.circular(
                                              15,
                                            ),
                                            child: (item.isSvg && bytes != null)
                                                ? SvgPicture.memory(
                                                    bytes,
                                                    fit: BoxFit.cover,
                                                  )
                                                : (bytes != null)
                                                ? Image.memory(
                                                    bytes,
                                                    fit: BoxFit.cover,
                                                    filterQuality:
                                                        FilterQuality.medium,
                                                  )
                                                : Container(
                                                    color: Colors.grey.shade200,
                                                    alignment: Alignment.center,
                                                    child: const Icon(
                                                      Icons
                                                          .image_not_supported_outlined,
                                                      color: Colors.grey,
                                                    ),
                                                  ),
                                          ),
                                        );
                                      },
                                    );
                                  }),
                                ),

                                Center(
                                  child: Obx(() {
                                    final count = controller.promos.length;
                                    if (count <= 1)
                                      return const SizedBox.shrink();
                                    return SmoothPageIndicator(
                                      controller:
                                          controller.promoPageController,
                                      count: count,
                                      effect: const WormEffect(
                                        dotColor: Colors.grey,
                                        activeDotColor: Color(0xFF12429A),
                                        dotHeight: 8,
                                        dotWidth: 8,
                                      ),
                                    );
                                  }),
                                ),

                                SizedBox(height: 2),

                                // 🔹 Slider Artikel
                                // 🔹 Artikel / Link lainnya
                                Padding(
                                  padding: const EdgeInsets.only(
                                    left: 12.0,
                                    top: 12.0,
                                  ),
                                  child: Text(
                                    'Artikel & Lainnya',
                                    style: TextStyle(
                                      fontSize: 20,
                                      fontWeight: FontWeight.bold,
                                    ),
                                  ),
                                ),

                                SizedBox(
                                  height: 180,
                                  child: Obx(() {
                                    if (controller.isLoadingArticle.value) {
                                      return const Center(
                                        child: CircularProgressIndicator(),
                                      );
                                    }
                                    final list = controller.articles;
                                    if (list.isEmpty) {
                                      return Center(
                                        child: Text(
                                          controller.articleError.value != null
                                              ? 'Gagal memuat promo'
                                              : 'Belum ada promo',
                                          style: const TextStyle(
                                            color: Colors.grey,
                                          ),
                                        ),
                                      );
                                    }
                                    return PageView.builder(
                                      controller:
                                          controller.artikelPageController,
                                      itemCount: list.length,
                                      itemBuilder: (_, index) {
                                        final item = list[index];
                                        final bytes = item.bytes;
                                        return Padding(
                                          padding: const EdgeInsets.symmetric(
                                            horizontal: 8,
                                            vertical: 8,
                                          ),
                                          child: ClipRRect(
                                            borderRadius: BorderRadius.circular(
                                              15,
                                            ),
                                            child: (item.isSvg && bytes != null)
                                                ? SvgPicture.memory(
                                                    bytes,
                                                    fit: BoxFit.cover,
                                                  )
                                                : (bytes != null)
                                                ? Image.memory(
                                                    bytes,
                                                    fit: BoxFit.cover,
                                                    filterQuality:
                                                        FilterQuality.medium,
                                                  )
                                                : Container(
                                                    color: Colors.grey.shade200,
                                                    alignment: Alignment.center,
                                                    child: const Icon(
                                                      Icons
                                                          .image_not_supported_outlined,
                                                      color: Colors.grey,
                                                    ),
                                                  ),
                                          ),
                                        );
                                      },
                                    );
                                  }),
                                ),

                                Center(
                                  child: Obx(() {
                                    final count = controller.articles.length;
                                    if (count <= 1)
                                      return const SizedBox.shrink();
                                    return SmoothPageIndicator(
                                      controller:
                                          controller.artikelPageController,
                                      count: count,
                                      effect: const WormEffect(
                                        dotColor: Colors.grey,
                                        activeDotColor: Color(0xFF12429A),
                                        dotHeight: 8,
                                        dotWidth: 8,
                                      ),
                                    );
                                  }),
                                ),

                                SizedBox(height: 12),
                              ],
                            ),
                          ),
                        ],
                      ),
                    ),
                  ],
                ),
              ),
            ),

            bottomNavigationBar: CustomBottomNavBar(
              currentIndex: controller.currentIndex.value,
              onTap: controller.changeTab,
              height: 80, // ukuran tinggi navbar
              iconSize: 40, // ukuran ikon lebih besar
            ),
          ),
        ],
      ),
    );
  }

  Widget _menuButton(IconData icon, String title, VoidCallback onTap) {
    return GestureDetector(
      onTap: onTap,
      child: Column(
        children: [
          CircleAvatar(
            backgroundColor: Color(0xFF12429A),
            child: Icon(icon, color: Colors.white),
          ),
          SizedBox(height: 6),
          Text(title, style: TextStyle(fontSize: 12)),
        ],
      ),
    );
  }

  Widget _buildArticleItem({
    required String title,
    required VoidCallback onTap,
  }) {
    return InkWell(
      onTap: onTap,
      child: Padding(
        padding: const EdgeInsets.symmetric(vertical: 6.0),
        child: Row(
          children: [
            Icon(Icons.article, color: Color(0xFF12429A), size: 20),
            SizedBox(width: 8),
            Expanded(
              child: Text(
                title,
                style: TextStyle(fontSize: 14, color: Colors.black87),
              ),
            ),
            Icon(Icons.chevron_right, size: 20),
          ],
        ),
      ),
    );
  }
}
