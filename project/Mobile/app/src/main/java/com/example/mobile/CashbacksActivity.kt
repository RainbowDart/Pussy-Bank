package com.example.mobile

import android.content.DialogInterface
import android.view.View
import android.view.ViewGroup
import android.widget.ArrayAdapter
import android.widget.LinearLayout
import android.widget.ScrollView
import android.widget.Spinner
import android.widget.TextView
import androidx.appcompat.app.AlertDialog
import androidx.core.content.ContextCompat

class CashbacksActivity : BaseSectionActivity() {

    override fun titleText() = "Кэшбек"
    override fun actionText() = "Выбрать кэшбек"

    override fun onAction() {
        runApi {
            val categories = ApiService.getList<CashbackCategory>("cashbacks/categories").orThrow()
            if (categories.isEmpty()) {
                DisplayConverters.toast(this, "Категории не загружены")
                return@runApi
            }
            val mine = ApiService.getList<Cashback>("cashbacks").orThrow()
            val connected = mine.filter { it.userId == SessionService.userId }.map { it.categoryId }.toSet()
            openPicker(categories, connected)
        }
    }

    private fun openPicker(categories: List<CashbackCategory>, connected: Set<Int>) {
        val firstFree = categories.indexOfFirst { it.id !in connected }
        if (firstFree < 0) {
            DisplayConverters.toast(this, "Все категории уже подключены")
            return
        }

        val labels = categories.map { c ->
            if (c.id in connected) "${c.name} · ${c.percent}% — уже подключено"
            else "${c.name} · ${c.percent}%"
        }
        val disabledIdx = categories.mapIndexedNotNull { i, c -> if (c.id in connected) i else null }.toSet()

        val spinner = Spinner(this)
        val adapter = object : ArrayAdapter<String>(this, android.R.layout.simple_spinner_item, labels) {
            override fun areAllItemsEnabled(): Boolean = false
            override fun isEnabled(position: Int): Boolean = position !in disabledIdx
            override fun getDropDownView(position: Int, convertView: View?, parent: ViewGroup): View {
                val v = super.getDropDownView(position, convertView, parent)
                val en = isEnabled(position)
                v.isEnabled = en
                v.alpha = if (en) 1f else 0.45f
                return v
            }
        }
        adapter.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item)
        spinner.adapter = adapter
        spinner.setSelection(firstFree)

        val box = LinearLayout(this).apply {
            orientation = LinearLayout.VERTICAL
            setPadding(dp(20), dp(8), dp(20), 0)
        }
        box.addView(TextView(this).apply {
            text = "Категория"
            textSize = 13f
            setTextColor(ContextCompat.getColor(this@CashbacksActivity, R.color.muted))
        })
        box.addView(spinner)
        val scroll = ScrollView(this).apply { addView(box) }

        AlertDialog.Builder(this)
            .setTitle("Выбрать кэшбек")
            .setView(scroll)
            .setNegativeButton("Отмена", null)
            .setPositiveButton("Сохранить", null)
            .create().apply {
                setOnShowListener {
                    getButton(DialogInterface.BUTTON_POSITIVE).setOnClickListener {
                        val pos = spinner.selectedItemPosition
                        if (pos in disabledIdx) {
                            DisplayConverters.toast(this@CashbacksActivity, "Категория уже подключена")
                            return@setOnClickListener
                        }
                        val cat = categories[pos]
                        dismiss()
                        runApi {
                            ApiService.postEmpty("cashbacks", CashbackDto(cat.id, 0.0)).orThrow()
                            DisplayConverters.toast(this@CashbacksActivity, "Кэшбек подключён")
                            reload()
                        }
                    }
                }
                show()
            }
    }

    private fun dp(v: Int): Int = (v * resources.displayMetrics.density).toInt()

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Cashback>("cashbacks").orThrow().map { c ->
            Row(
                title = c.category?.name ?: "Категория #${c.categoryId}",
                subtitle = "${c.category?.percent ?: 0.0}% кэшбек",
                meta = "Накоплено ${DisplayConverters.money(c.balance)} ₽ · ${DisplayConverters.date(c.lastUpdated)}",
                tag = "Подключено",
                tagColor = R.color.success,
                action2 = if (SessionService.canDelete) "Удалить" else null,
                onAction2 = if (SessionService.canDelete) ({ confirmDelete("кэшбек #${c.id}", "cashbacks/${c.id}") }) else null
            )
        }
}