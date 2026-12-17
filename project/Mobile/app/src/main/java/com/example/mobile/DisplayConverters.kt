package com.example.mobile

import android.content.Context
import android.widget.Toast
import androidx.appcompat.app.AlertDialog
import java.text.DecimalFormat
import java.text.DecimalFormatSymbols
import java.text.SimpleDateFormat
import java.util.Locale
import java.util.TimeZone

object DisplayConverters {

    private val moneyFmt = DecimalFormat("#,##0.00", DecimalFormatSymbols(Locale("ru")).apply { groupingSeparator = ' ' })

    fun money(v: Double): String = moneyFmt.format(v)

    fun symbol(cur: String): String = when (cur) {
        "RUB" -> "₽"; "USD" -> "$"; "EUR" -> "€"; else -> cur
    }

    fun date(iso: String): String = try {
        val parser = SimpleDateFormat("yyyy-MM-dd'T'HH:mm:ss", Locale.US).apply { timeZone = TimeZone.getTimeZone("UTC") }
        val d = parser.parse(iso.take(19)) ?: return iso
        SimpleDateFormat("dd.MM.yyyy HH:mm", Locale("ru")).format(d)
    } catch (e: Exception) { iso }

    fun cardNumber(s: String): String = s.chunked(4).joinToString(" ")

    fun roleLabel(role: String): String = when (role) {
        "Admin" -> "Администратор"; "Employee" -> "Сотрудник"; else -> "Клиент"
    }

    fun toast(ctx: Context, msg: String) { Toast.makeText(ctx, msg, Toast.LENGTH_LONG).show() }

    fun confirm(ctx: Context, title: String, msg: String, onYes: () -> Unit) {
        AlertDialog.Builder(ctx).setTitle(title).setMessage(msg)
            .setPositiveButton("Удалить") { _, _ -> onYes() }
            .setNegativeButton("Отмена", null).show()
    }
}