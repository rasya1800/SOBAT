import 'package:flutter/material.dart';
import 'package:get/get.dart';
import 'package:flutter_html/flutter_html.dart';
import '../controllers/privacy_controller.dart';

class PrivacyScreen extends GetView<PrivacyController> {
  const PrivacyScreen({super.key});

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        backgroundColor: const Color(0xFF12429A),
        title: const Text(
          'KEBIJAKAN & PRIVASI',
          style: TextStyle(
            color: Colors.white,
            fontSize: 25,
            fontWeight: FontWeight.bold,
          ),
        ),
        iconTheme: const IconThemeData(color: Colors.white),
        actions: [
          IconButton(
            icon: const Icon(Icons.refresh, color: Colors.white),
            onPressed: controller.fetchPrivacy,
          ),
        ],
      ),
      body: Column(
        children: [
          // search
          Padding(
            padding: const EdgeInsets.all(12),
            child: TextField(
              onChanged: controller.setQuery,
              decoration: InputDecoration(
                hintText: 'Cari kebijakan…',
                prefixIcon: const Icon(Icons.search),
                filled: true,
                fillColor: Colors.grey[200],
                border: OutlineInputBorder(
                  borderRadius: BorderRadius.circular(12),
                  borderSide: BorderSide.none,
                ),
              ),
            ),
          ),

          // list
          Expanded(
            child: Obx(() {
              if (controller.isLoading.value) {
                return const Center(child: CircularProgressIndicator());
              }
              if (controller.error.value != null) {
                return _ErrorState(
                  message: controller.error.value!,
                  onRetry: controller.fetchPrivacy,
                );
              }

              final data = controller.filtered;
              if (data.isEmpty) {
                return const Center(child: Text('Tidak ada data'));
              }

              return RefreshIndicator(
                onRefresh: controller.fetchPrivacy,
                child: ListView.separated(
                  padding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
                  itemCount: data.length,
                  separatorBuilder: (_, __) => const SizedBox(height: 12),
                  itemBuilder: (_, i) {
                    final it = data[i];
                    return Container(
                      decoration: BoxDecoration(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(12),
                        border: Border.all(color: Colors.grey.shade300),
                        boxShadow: [
                          BoxShadow(
                            color: Colors.black.withOpacity(0.05),
                            blurRadius: 6,
                            offset: const Offset(0, 3),
                          ),
                        ],
                      ),
                      child: ExpansionTile(
                        tilePadding: const EdgeInsets.symmetric(horizontal: 12),
                        childrenPadding: const EdgeInsets.fromLTRB(
                          12,
                          0,
                          12,
                          12,
                        ),
                        title: Text(
                          it.title,
                          style: const TextStyle(fontWeight: FontWeight.w700),
                        ),
                        subtitle: (it.lastUpdate != null)
                            ? Text(
                                'Update: ${it.lastUpdate}',
                                style: TextStyle(
                                  color: Colors.grey.shade600,
                                  fontSize: 12,
                                ),
                              )
                            : null,
                        children: [
                          Html(
                            data: it.descHtml,
                            style: {
                              "body": Style(
                                margin: Margins.zero,
                                padding: HtmlPaddings.zero,
                                fontSize: FontSize(14),
                                color: const Color(0xFF222222),
                                lineHeight: const LineHeight(1.5),
                              ),
                              "p": Style(margin: Margins.only(bottom: 8)),
                              "ul": Style(margin: Margins.only(left: 16)),
                              "ol": Style(margin: Margins.only(left: 16)),
                              "li": Style(margin: Margins.only(bottom: 6)),
                              "h1": Style(
                                fontSize: FontSize(20),
                                fontWeight: FontWeight.w700,
                              ),
                              "h2": Style(
                                fontSize: FontSize(18),
                                fontWeight: FontWeight.w700,
                              ),
                              "h3": Style(
                                fontSize: FontSize(16),
                                fontWeight: FontWeight.w700,
                              ),
                            },
                          ),
                        ],
                      ),
                    );
                  },
                ),
              );
            }),
          ),
        ],
      ),
    );
  }
}

class _ErrorState extends StatelessWidget {
  const _ErrorState({required this.message, required this.onRetry});
  final String message;
  final VoidCallback onRetry;

  @override
  Widget build(BuildContext context) {
    return Center(
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          const Icon(Icons.error_outline, size: 48, color: Colors.redAccent),
          const SizedBox(height: 8),
          Text(
            'Gagal memuat\n$message',
            textAlign: TextAlign.center,
            style: const TextStyle(color: Colors.redAccent),
          ),
          const SizedBox(height: 8),
          OutlinedButton.icon(
            onPressed: onRetry,
            icon: const Icon(Icons.refresh),
            label: const Text('Coba lagi'),
          ),
        ],
      ),
    );
  }
}
