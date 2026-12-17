package com.example.mobile

class CreditsActivity : BaseSectionActivity() {

    override fun titleText() = "Кредиты"
    override fun actionText() = "Взять кредит"

    override fun onAction() {
        Forms.show(this, "Новый кредит", listOf(
            Forms.Field("amount", "Сумма", number = true),
            Forms.Field("rate", "Ставка, % годовых", number = true, default = "12"),
            Forms.Field("term", "Срок, месяцев", number = true, default = "12")
        ), "Оформить") { v ->
            val amount = InputParser.decimal(v["amount"])
            val rate = InputParser.decimal(v["rate"])
            val term = InputParser.positiveInt(v["term"])
            if (amount == null || rate == null || term == null || amount <= 0) {
                DisplayConverters.toast(this, "Проверь сумму, ставку и срок")
            } else {
                runApi {
                    ApiService.post<Credit>("credits", CreditDto(amount, rate, term)).orThrow()
                    DisplayConverters.toast(this, "Кредит оформлен")
                    reload()
                }
            }
        }
    }

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Credit>("credits").orThrow().map { c ->
            Row(
                title = "${DisplayConverters.money(c.amount)} ₽ под ${c.interestRate}%",
                subtitle = "${c.termMonths} мес · платёж ${DisplayConverters.money(c.monthlyPayment)} ₽/мес",
                meta = "Остаток долга ${DisplayConverters.money(c.remainingDebt)} ₽ · от ${DisplayConverters.date(c.issuedAt)}",
                tag = if (c.status == "Active") "Активен" else c.status,
                tagColor = if (c.status == "Active") R.color.success else R.color.muted,
                action2 = if (SessionService.canDelete) "Удалить" else null,
                onAction2 = if (SessionService.canDelete) ({ confirmDelete("кредит #${c.id}", "credits/${c.id}") }) else null
            )
        }
}