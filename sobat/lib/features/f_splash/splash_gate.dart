import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:get_storage/get_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '/configs/app_routes.dart';

class SplashGate extends StatefulWidget {
  const SplashGate({super.key});

  @override
  State<SplashGate> createState() => _SplashGateState();
}

class _SplashGateState extends State<SplashGate> {
  @override
  void initState() {
    super.initState();
    // Jalankan setelah frame pertama supaya aman di web
    WidgetsBinding.instance.addPostFrameCallback((_) => _decide());
  }

  Future<void> _decide() async {
    try {
      final box = GetStorage();
      final hasSeenOnboarding = box.read('hasSeenOnboarding') ?? false;

      final sp = await SharedPreferences.getInstance();
      final idStr = sp.getString('ID_CUST');
      final profileJson = sp.getString('profile_json');
      final loggedIn =
          (idStr != null && idStr.isNotEmpty) ||
          (profileJson != null && profileJson.isNotEmpty);

      if (!mounted) return;

      // ✅ PRIORITAS: LOGIN > ONBOARDING > LOGIN SCREEN
      if (loggedIn) {
        Get.offAllNamed(AppRoutes.DASHBOARD);
      } else if (!hasSeenOnboarding) {
        Get.offAllNamed(AppRoutes.ONBOARDING);
      } else {
        Get.offAllNamed(AppRoutes.AUTH);
      }
    } catch (e, st) {
      debugPrint('[Splash] error: $e\n$st');
      if (!mounted) return;
      Get.offAllNamed(AppRoutes.AUTH);
    }
  }

  @override
  Widget build(BuildContext context) {
    return const Scaffold(body: Center(child: CircularProgressIndicator()));
  }
}
