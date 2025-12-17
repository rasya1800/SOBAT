import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:package_info_plus/package_info_plus.dart';
import '../../services/app_update_service.dart';
import 'update_required_page.dart';

class VersionGate extends StatefulWidget {
  final Widget child;
  const VersionGate({super.key, required this.child});
  @override
  State<VersionGate> createState() => _VersionGateState();
}

class _VersionGateState extends State<VersionGate> with WidgetsBindingObserver {
  final _svc = AppUpdateService();
  bool _checking = true;
  AppConfig? _cfg;
  String _current = '';
  bool _pushed = false; // cegah double-push

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _check();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    super.dispose();
  }

  // Saat balik dari Store dan page sudah ketutup, gate akan cek lagi saat app rebuild berikutnya.
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) async {
    if (state == AppLifecycleState.resumed && !_pushed) {
      _check();
    }
  }

  Future<void> _check() async {
    setState(() => _checking = true);
    try {
      final info = await PackageInfo.fromPlatform();
      _current = info.version;
      final result = await _svc.check();
      _cfg = result.cfg;
      _current = result.current;

      if (!mounted) return;

      final latest = _cfg?.latestVersion;
      final isBlocked =
          latest != null && _svc.compareVersions(_current, latest) != 0;

      if (isBlocked && !_pushed && _cfg != null) {
        _pushed = true;
        // Pindah ke halaman update (tanpa bisa back)
        Future.microtask(() {
          Get.to(
            () => UpdateRequiredPage(cfg: _cfg!, currentVersion: _current),
          )!.then((_) {
            // kalau halaman ditutup (berhasil update), reset state biar cek ulang
            _pushed = false;
            _check();
          });
        });
      }
    } finally {
      if (mounted) setState(() => _checking = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    // Gate tidak menutup UI utama; ketika blocked, user langsung dinavigasi ke page update.
    return widget.child;
  }
}
