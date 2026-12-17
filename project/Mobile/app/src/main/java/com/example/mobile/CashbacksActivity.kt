package com.example.mobile

class CashbacksActivity : BaseSectionActivity() {

    override fun titleText() = "Кэшбек"
    override fun actionText() = "Выбрать кэшбек"

    override fun onAction() {
        runApi {
            val categories = ApiService.getList<CashbackCategory>("cashbacks/categories").orThrow()
            if (categories.isEmpty()) { DisplayConverters.toast(this, "Категории не загружены"); return@runApi }
            val labels = categories.map { "${it.name} · ${it.percent}%" }
            Forms.show(this, "Категория кэшбека", listOf(
                Forms.Field("category", "Категория", options = labels),
                Forms.Field("balance", "Пополнить на сумму (0 — просто выбор)", number = true, default = "0")
            ), "Сохранить") { v ->
                val cat = categories[labels.indexOf(v["category"])]
                val balance = InputParser.decimal(v["balance"]) ?: 0.0
                runApi {
                    ApiService.postEmpty("cashbacks", CashbackDto(cat.id, balance)).orThrow()
                    DisplayConverters.toast(this, "Кэшбек сохранён")
                    reload()
                }
            }
        }
    }

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Cashback>("cashbacks").orThrow().map { c ->
            Row(
                title = c.category?.name ?: "Категория #${c.categoryId}",
                subtitle = "${c.category?.percent ?: 0.0}% кэшбек",
                meta = "Накоплено ${DisplayConverters.money(c.balance)} ₽ · ${DisplayConverters.date(c.lastUpdated)}",
                action2 = if (SessionService.canDelete) "Удалить" else null,
                onAction2 = if (SessionService.canDelete) ({ confirmDelete("кэшбек #${c.id}", "cashbacks/${c.id}") }) else null
            )
        }
}