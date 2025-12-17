import 'package:get/get.dart';
import '../models/tnc_model.dart';
import '../services/tnc_service.dart';
import '../../../constants/constant.dart';
import 'package:sobat/services/api_client.dart'; // <-- sesuaikan path

class TncController extends GetxController {
  // Ganti kalau perlu: lebih aman pakai IP server saat di device/emulator
  static const String _apiBase = '${AppConstants.apiUrl}';
  late final TncApi _api = TncApi(_apiBase);

  final isLoading = true.obs;
  final error = RxnString();
  final items = <TncModel>[].obs;

  @override
  void onInit() {
    super.onInit();
    load();
  }

  Future<void> load() async {
    isLoading.value = true;
    error.value = null;
    try {
      final list = await _api.fetchList();
      items.assignAll(list);
    } catch (e) {
      error.value = e.toString();
      items.clear();
    } finally {
      isLoading.value = false;
    }
  }

  Future<void> refreshTnc() => load();
}
