import 'package:get/get.dart';
import 'package:sobat/features/f_profile/bindings/profile_binding.dart';
import 'package:sobat/features/f_profile/screens/profile_screen.dart';

import '../features/f_splash/splash_binding.dart';
import '../features/f_splash/splash_gate.dart';

import 'package:sobat/features/f_auth/screens/auth_login_screen.dart';

import '../features/f_dashboard/screens/dashboard_screen.dart';
import '../features/f_dashboard/screens/dashboard_setting_screen.dart';
import '../features/f_dashboard/bindings/dashboard_binding.dart';

import '../features/f_voucher/screens/voucher_screen.dart';
import '../features/f_voucher/bindings/voucher_binding.dart';

import '../features/f_poin/screens/poin_screen.dart';
import '../features/f_poin/screens/poin_history_screen.dart';
import '../features/f_poin/screens/poin_tukar_screen.dart';
import '../features/f_poin/bindings/poin_binding.dart';

import '../widgets/onboarding_screen.dart';

import '../features/f_auth/screens/auth_screen.dart';
import '../features/f_auth/screens/auth_forgot_pin_screen.dart';
import '../features/f_auth/screens/auth_register_screen.dart';
import '../features/f_auth/bindings/auth_binding.dart';

import '/configs/network/network_gate.dart';

import '../features/f_catalog/screens/catalog_screen.dart';
import '../features/f_catalog/screens/catalog_detail_screen.dart';
import '../features/f_catalog/bindings/catalog_binding.dart';

import 'package:sobat/features/f_tnc/screens/tnc_screen.dart';
import 'package:sobat/features/f_tnc/bindings/tnc_binding.dart';

import 'package:sobat/features/f_privacy/bindings/privacy_binding.dart';
import 'package:sobat/features/f_privacy/screens/privacy_screen.dart';

import 'package:sobat/features/f_aboutus/bindings/aboutus_binding.dart';
import 'package:sobat/features/f_aboutus/screens/aboutus_screen.dart';

import 'package:sobat/features/f_faq/bindings/faq_binding.dart';
import 'package:sobat/features/f_faq/screens/faq_screen.dart';

import 'app_routes.dart';

class AppPages {
  static final routes = [
    GetPage(
      name: AppRoutes.DASHBOARD,
      page: () => NetworkGate(child: DashboardScreen()),
      binding: DashboardBinding(),
    ),
    GetPage(
      name: AppRoutes.DASHBOARD_SETTING,
      page: () => NetworkGate(child: DashboardSettingScreen()),
      binding: DashboardBinding(),
    ),

    //splash
    GetPage(
      name: AppRoutes.SPLASH,
      page: () => NetworkGate(child: SplashGate()),
      binding: SplashBinding(),
    ),
    GetPage(
      name: AppRoutes.ONBOARDING,
      page: () => NetworkGate(child: OnboardingScreen()),
    ),

    //Auth
    GetPage(
      name: AppRoutes.AUTH,
      page: () => NetworkGate(child: AuthScreen()),
      binding: AuthBinding(),
    ),
    GetPage(
      name: AppRoutes.AUTHREGISTER,
      page: () => NetworkGate(child: AuthRegisterScreen()),
      binding: AuthBinding(),
    ),
    GetPage(
      name: AppRoutes.AUTHLOGIN,
      page: () => NetworkGate(child: AuthLoginScreen()),
      binding: AuthBinding(),
    ),
    GetPage(
      name: AppRoutes.AUTHFORGOT,
      page: () => NetworkGate(child: AuthForgotPinScreen()),
      binding: AuthBinding(),
    ),

    //catalog
    GetPage(
      name: AppRoutes.CATALOG,
      page: () => NetworkGate(child: CatalogScreen()),
      binding: CatalogBinding(),
    ),
    GetPage(
      name: AppRoutes.CATALOGDETAIL,
      page: () => NetworkGate(child: CatalogDetailScreen()),
      binding: CatalogBinding(),
    ),

    //Voucher
    GetPage(
      name: AppRoutes.VOUCHER,
      page: () => NetworkGate(child: VoucherScreen()),
      binding: VoucherBinding(),
    ),

    //[POIN]
    GetPage(
      name: AppRoutes.POIN,
      page: () => NetworkGate(child: PoinScreen()),
      binding: PoinBinding(),
    ),
    GetPage(
      name: AppRoutes.POINHISTORY,
      page: () => NetworkGate(child: PoinHistoryScreen()),
      binding: PoinBinding(),
    ),
    GetPage(
      name: AppRoutes.POINTUKAR,
      page: () => NetworkGate(child: PoinTukarScreen()),
      binding: PoinBinding(),
    ),

    //TNC
    GetPage(
      name: AppRoutes.TNC,
      page: () => const TncScreen(),
      binding: TncBinding(),
    ),

    //privacy
    GetPage(
      name: AppRoutes.PRIVACY,
      page: () => const PrivacyScreen(),
      binding: PrivacyBinding(),
    ),

    //faq
    GetPage(
      name: AppRoutes.FAQ,
      page: () => const FaqScreen(),
      binding: FaqBinding(),
    ),

    //faq
    GetPage(
      name: AppRoutes.ABOUTUS,
      page: () => const AboutUsScreen(),
      binding: AboutUsBinding(),
    ),

    //faq
    GetPage(
      name: AppRoutes.PROFILE,
      page: () => const ProfileScreen(),
      binding: ProfileBinding(),
    ),
  ];
}
