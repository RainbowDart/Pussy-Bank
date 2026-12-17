package com.example.mobile

object InputParser {

    fun decimal(raw: String?): Double? {
        if (raw.isNullOrBlank()) return null
        val s = raw.trim().replace("\u00A0", "").replace(" ", "").replace(",", ".")
        val v = s.toDoubleOrNull() ?: return null
        return if (v.isFinite()) v else null
    }

    fun positiveInt(raw: String?): Int? {
        val v = decimal(raw) ?: return null
        return if (v > 0 && v == Math.floor(v)) v.toInt() else null
    }
}