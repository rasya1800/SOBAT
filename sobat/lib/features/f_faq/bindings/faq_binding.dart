// lib/features/f_faq/bindings/faq_binding.dart
import 'package:get/get.dart';
import '../controllers/faq_controller.dart';

class FaqBinding extends Bindings {
  @override
  void dependencies() {
    Get.lazyPut<FaqController>(() => FaqController());
  }
}
