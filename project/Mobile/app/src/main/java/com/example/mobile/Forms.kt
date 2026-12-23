package com.example.mobile

import android.content.Context
import android.content.DialogInterface
import android.text.InputType
import android.view.ViewGroup
import android.widget.ArrayAdapter
import android.widget.EditText
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.Spinner
import android.widget.TextView
import androidx.appcompat.app.AlertDialog
import androidx.core.content.ContextCompat

object Forms {

    data class Field(
        val key: String,
        val label: String,
        val options: List<String>? = null,
        val number: Boolean = false,
        val default: String = ""
    )

    fun show(
        ctx: Context,
        title: String,
        fields: List<Field>,
        okText: String = "Сохранить",
        onOk: (Map<String, String>) -> Unit
    ) {
        val density = ctx.resources.displayMetrics.density
        fun dp(v: Int) = (v * density).toInt()

        val box = LinearLayout(ctx).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(22), dp(10), dp(22), dp(4))
        }
        val inputs = mutableMapOf<String, () -> String>()

        fields.forEachIndexed { index, f ->
            box.addView(TextView(ctx).apply {
                text = f.label
                textSize = 11f
                letterSpacing = 0.12f
                isAllCaps = true
                setTextColor(ContextCompat.getColor(ctx, R.color.muted))
                val lp = LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT
                )
                lp.topMargin = if (index == 0) 0 else dp(16)
                layoutParams = lp
            })

            if (f.options != null) {
                val sp = Spinner(ctx)
                sp.adapter = ArrayAdapter(ctx, android.R.layout.simple_spinner_item, f.options).apply {
                    setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item)
                }
                val idx = f.options.indexOf(f.default)
                if (idx >= 0) sp.setSelection(idx)
                val lp = LinearLayout.LayoutParams(
                    ViewGroup.LayoutParams.MATCH_PARENT,
                    ViewGroup.LayoutParams.WRAP_CONTENT
                )
                lp.topMargin = dp(4)
                sp.layoutParams = lp
                box.addView(sp)
                inputs[f.key] = { sp.selectedItem?.toString() ?: "" }
            } else {
                val et = EditText(ctx).apply {
                    setText(f.default)
                    hint = f.label
                    inputType = if (f.number) InputType.TYPE_CLASS_NUMBER or InputType.TYPE_NUMBER_FLAG_DECIMAL
                    else InputType.TYPE_CLASS_TEXT
                    val lp = LinearLayout.LayoutParams(
                        ViewGroup.LayoutParams.MATCH_PARENT,
                        ViewGroup.LayoutParams.WRAP_CONTENT
                    )
                    lp.topMargin = dp(6)
                    layoutParams = lp
                }
                box.addView(et)
                inputs[f.key] = {
                    if (f.number) et.text.toString().trim().replace(",", ".")
                    else et.text.toString().trim()
                }
            }
        }

        val scroll = ScrollView(ctx).apply { addView(box) }
        AlertDialog.Builder(ctx).setTitle(title).setView(scroll)
            .setNegativeButton("Отмена", null)
            .setPositiveButton(okText, null)
            .create().apply {
                setOnShowListener {
                    getButton(DialogInterface.BUTTON_POSITIVE).setOnClickListener {
                        val values = inputs.mapValues { it.value() }
                        if (values.values.any { it.isEmpty() }) {
                            DisplayConverters.toast(ctx, "Заполни все поля")
                            return@setOnClickListener
                        }
                        dismiss()
                        onOk(values)
                    }
                }
                show()
            }
    }
}
