// lib/configs/network/network_gate.dart
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:sobat/configs/network/network_controller.dart';
import 'package:sobat/configs/network/network_off_screen.dart';

class NetworkGate extends StatelessWidget {
  final Widget child;
  const NetworkGate({super.key, required this.child});

  @override
  Widget build(BuildContext context) {
    final net = Get.find<NetworkController>();
    return Obx(() => net.isOnline.value ? child : const NetworkOffScreen());
  }
}
