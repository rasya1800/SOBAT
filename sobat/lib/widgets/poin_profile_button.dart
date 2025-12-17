// File: lib/widgets/upload_qr_bottom_bar.dart
import 'package:flutter/material.dart';

Widget poinbutton(IconData icon, String title, VoidCallback onTap) {
  return GestureDetector(
    onTap: onTap,
    child: Column(
      children: [
        CircleAvatar(
          backgroundColor: Color(0xFF12429A),
          child: Icon(icon, color: Colors.white),
        ),
        SizedBox(height: 6),
        Text(title, style: TextStyle(fontSize: 12)),
      ],
    ),
  );
}
