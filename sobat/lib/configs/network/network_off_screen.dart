// lib/core/network/no_internet_screen.dart
import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'network_controller.dart';

class NetworkOffScreen extends StatelessWidget {
  const NetworkOffScreen({super.key});

  @override
  Widget build(BuildContext context) {
    final net = Get.find<NetworkController>();
    return Scaffold(
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              const Icon(Icons.wifi_off, size: 72, color: Colors.grey),
              const SizedBox(height: 12),
              const Text(
                'Tidak ada koneksi internet',
                style: TextStyle(fontSize: 18, fontWeight: FontWeight.w600),
              ),
              const SizedBox(height: 6),
              Text(
                'Periksa koneksi Anda lalu coba lagi.',
                style: TextStyle(color: Colors.grey[700]),
                textAlign: TextAlign.center,
              ),
              const SizedBox(height: 16),
              ElevatedButton.icon(
                onPressed: net.retry,
                icon: const Icon(Icons.refresh),
                label: const Text('Coba Lagi'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
