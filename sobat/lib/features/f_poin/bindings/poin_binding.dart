import 'package:get/get.dart';
import '../controllers/poin_controller.dart';
import '../controllers/poin_tukar_controller.dart';

class PoinBinding extends Bindings {
  @override
  void dependencies() {
    Get.lazyPut<PoinController>(() => PoinController());
    Get.lazyPut<PoinTukarController>(() => PoinTukarController());
  }
}
