package com.example.mobile

class AccountsActivity : BaseSectionActivity() {

    override fun titleText() = "Счета"
    override fun actionText() = "Открыть счёт"

    override fun onAction() {
        Forms.show(this, "Новый счёт", listOf(
            Forms.Field("balance", "Начальный баланс", number = true, default = "0"),
            Forms.Field("currency", "Валюта", options = listOf("RUB", "USD", "EUR"), default = "RUB"),
            Forms.Field("type", "Тип", options = listOf("Debit", "Credit"), default = "Debit")
        ), "Открыть") { v ->
            runApi {
                val dto = NewAccountDto(InputParser.decimal(v["balance"]) ?: 0.0, v["currency"]!!, v["type"]!!)
                ApiService.post<Account>("accounts", dto).orThrow()
                DisplayConverters.toast(this, "Счёт открыт")
                reload()
            }
        }
    }

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Account>("accounts").orThrow().map { a ->
            Row(
                title = a.accountNumber,
                subtitle = "${DisplayConverters.money(a.balance)} ${a.currency} · ${if (a.type == "Debit") "Дебетовый" else "Кредитный"}",
                meta = "Открыт ${DisplayConverters.date(a.createdAt)}" +
                        if (SessionService.isAdmin || SessionService.isEmployee) " · владелец #${a.userId}" else "",
                action2 = if (SessionService.canDelete) "Удалить" else null,
                onAction2 = if (SessionService.canDelete) ({ confirmDelete("счёт ${a.accountNumber}", "accounts/${a.id}") }) else null
            )
        }
}