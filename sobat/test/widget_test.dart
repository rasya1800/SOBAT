// test/widget_test.dart
import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:get_storage/get_storage.dart';
import 'package:shared_preferences/shared_preferences.dart';
import 'package:get/get.dart';

import 'package:sobat/main.dart';
import 'package:sobat/configs/app_routes.dart';
import 'package:sobat/configs/app_pages.dart';

// Import screen untuk verifikasi (atau pakai text unik di screen tsb)
import 'package:sobat/features/f_dashboard/screens/dashboard_screen.dart';
import 'package:sobat/features/f_auth/screens/auth_login_screen.dart';
import 'package:sobat/widgets/onboarding_screen.dart';

void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  setUp(() async {
    // Isolasi GetX & storage biar tiap test bersih
    Get.reset();
    await GetStorage.init('testBox');
  });

  testWidgets('Tanpa session & belum onboarding → ONBOARDING', (
    WidgetTester tester,
  ) async {
    // Bersihkan SharedPreferences (tanpa session)
    SharedPreferences.setMockInitialValues({});
    // GetStorage: belum pernah lihat onboarding
    final box = GetStorage('testBox');
    await box.erase();
    box.write('hasSeenOnboarding', false);

    // Run app (pakai SPLASH sebagai initialRoute sesuai main.dart terbaru)
    await tester.pumpWidget(const MyApp());
    await tester.pump(); // frame pertama
    await tester.pump(const Duration(milliseconds: 500)); // kasih waktu Splash
    await tester.pumpAndSettle();

    // Verifikasi mendarat ke onboarding
    expect(find.byType(OnboardingScreen), findsOneWidget);
  });

  testWidgets('Sudah onboarding tapi tanpa session → AUTHLOGIN', (
    WidgetTester tester,
  ) async {
    SharedPreferences.setMockInitialValues({});
    final box = GetStorage('testBox');
    await box.erase();
    box.write('hasSeenOnboarding', true);

    await tester.pumpWidget(const MyApp());
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pumpAndSettle();

    // Verifikasi mendarat ke login
    expect(find.byType(AuthLoginScreen), findsOneWidget);
  });

  testWidgets('Sudah onboarding + ada session → DASHBOARD', (
    WidgetTester tester,
  ) async {
    // Simulasikan sesi tersimpan
    SharedPreferences.setMockInitialValues({
      'ID_CUST': '3',
      // optional:
      // 'profile_json': '{"NAMA":"Tester"}',
      // 'noHp': '08123456789',
    });
    final box = GetStorage('testBox');
    await box.erase();
    box.write('hasSeenOnboarding', true);

    await tester.pumpWidget(const MyApp());
    await tester.pump();
    await tester.pump(const Duration(milliseconds: 500));
    await tester.pumpAndSettle();

    // Verifikasi mendarat ke dashboard
    expect(find.byType(DashboardScreen), findsOneWidget);
    // Atau cek teks unik di Dashboard, mis: "Promo"
    expect(find.text('Promo'), findsOneWidget);
  });

  // (Opsional) kalau kamu masih mempertahankan MyApp(initialRoute: ...)
  // kamu bisa buat test sederhana:
  testWidgets('Boot langsung ke route tertentu (smoke)', (tester) async {
    await tester.pumpWidget(
      GetMaterialApp(
        initialRoute: AppRoutes.DASHBOARD,
        getPages: AppPages.routes,
      ),
    );
    await tester.pumpAndSettle();
    expect(find.byType(DashboardScreen), findsOneWidget);
  });
}
