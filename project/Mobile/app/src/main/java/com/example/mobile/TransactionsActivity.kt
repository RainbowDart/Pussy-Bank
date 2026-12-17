package com.example.mobile

class TransactionsActivity : BaseSectionActivity() {

    override fun titleText() = "История операций"

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Transaction>("transactions").orThrow()
            .sortedByDescending { it.date }
            .map { t ->
                Row(
                    title = "${DisplayConverters.money(t.amount)} ${DisplayConverters.symbol(t.fromAccount?.currency ?: "RUB")}",
                    subtitle = "${t.fromAccount?.accountNumber ?: t.fromAccountId} → ${t.toAccount?.accountNumber ?: t.toAccountId}",
                    meta = DisplayConverters.date(t.date),
                    tag = if (t.type == "Transfer") "Перевод" else t.type,
                    tagColor = R.color.accent
                )
            }
}