import 'package:get/get.dart';
import 'package:get_storage/get_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import '/configs/app_routes.dart';

class SplashController extends GetxController {
  @override
  void onReady() {
    super.onReady();
    _decide();
  }

  Future<void> _decide() async {
    final box = GetStorage();
    final hasSeenOnboarding = box.read('hasSeenOnboarding') ?? false;

    final sp = await SharedPreferences.getInstance();
    final idStr = sp.getString('ID_CUST');
    final profileJson = sp.getString('profile_json');
    final loggedIn =
        (idStr != null && idStr.isNotEmpty) ||
        (profileJson != null && profileJson.isNotEmpty);

    // (opsional) log debug
    // print('[SPLASH] hasSeen=$hasSeenOnboarding, id=$idStr, hasProfile=${profileJson?.isNotEmpty == true}');

    if (!hasSeenOnboarding) {
      Get.offAllNamed(AppRoutes.ONBOARDING);
      return;
    }

    if (loggedIn) {
      Get.offAllNamed(AppRoutes.DASHBOARD);
    } else {
      Get.offAllNamed(AppRoutes.AUTHLOGIN);
    }
  }
}
