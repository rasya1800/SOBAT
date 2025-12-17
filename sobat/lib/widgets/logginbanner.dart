// lib/widgets/profile_banner.dart
import 'package:flutter/material.dart';

/// Banner profil sederhana: avatar inisial + nama + nomor telp (ter-mask).
class ProfileBanner extends StatelessWidget {
  final String name;
  final String phone;
  final VoidCallback? onTap;
  final Color avatarColor;
  final Color? backgroundColor;

  const ProfileBanner({
    super.key,
    required this.name,
    required this.phone,
    this.onTap,
    this.avatarColor = const Color(0xFF12429A),
    this.backgroundColor,
  });

  @override
  Widget build(BuildContext context) {
    final displayName = name.trim().isEmpty ? '-' : name.trim();
    final initials = _initials(displayName);
    final maskedPhone = _maskIndoPhone(phone);

    return Container(
      padding: const EdgeInsets.all(12),
      decoration: BoxDecoration(
        color: backgroundColor ?? Colors.white,
        borderRadius: BorderRadius.circular(16),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withOpacity(0.08),
            blurRadius: 8,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: InkWell(
        borderRadius: BorderRadius.circular(16),
        onTap: onTap,
        child: Row(
          children: [
            CircleAvatar(
              radius: 22,
              backgroundColor: avatarColor,
              child: Text(
                initials,
                style: const TextStyle(
                  color: Colors.white,
                  fontWeight: FontWeight.bold,
                ),
              ),
            ),
            const SizedBox(width: 10),
            Expanded(
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(
                    displayName,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(
                      fontSize: 16,
                      fontWeight: FontWeight.w700,
                    ),
                  ),
                  const SizedBox(height: 2),
                  Text(
                    maskedPhone,
                    style: const TextStyle(color: Colors.black54),
                  ),
                ],
              ),
            ),
          ],
        ),
      ),
    );
  }

  // ========== Helpers ==========
  static String _initials(String name) {
    if (name.isEmpty) return '?';
    final parts = name
        .split(RegExp(r'\s+'))
        .where((e) => e.isNotEmpty)
        .toList();
    final first = parts.isNotEmpty ? parts.first[0] : '';
    final last = parts.length > 1 ? parts.last[0] : '';
    final s = (first + last).toUpperCase();
    return s.isEmpty ? '?' : s;
  }

  /// Hasil contoh: "+62 858 8888 ****"
  static String _maskIndoPhone(String raw) {
    if (raw.isEmpty) return '****';
    // normalisasi
    var s = raw.replaceAll(RegExp(r'[^\d+]'), '');
    if (s.startsWith('0')) s = '+62${s.substring(1)}';
    if (s.startsWith('62')) s = '+$s';

    String prefix = '';
    String rest = s;
    if (s.startsWith('+62')) {
      prefix = '+62 ';
      rest = s.substring(3);
    }

    rest = rest.replaceAll(RegExp(r'\D'), '');
    if (rest.isEmpty) return '${prefix}****';

    // mask 4 digit terakhir
    if (rest.length <= 4) return '${prefix}****';
    final visible = rest.substring(0, rest.length - 4);
    const masked = '****';

    // grup spasi: 3-4-4-...
    final buf = StringBuffer();
    for (int i = 0; i < visible.length; i++) {
      if (i == 3 || i == 7 || (i > 7 && (i - 3) % 4 == 0)) buf.write(' ');
      buf.write(visible[i]);
    }
    final vis = buf.toString().trim();
    return vis.isEmpty ? '${prefix}$masked' : '$prefix$vis $masked';
  }
}
