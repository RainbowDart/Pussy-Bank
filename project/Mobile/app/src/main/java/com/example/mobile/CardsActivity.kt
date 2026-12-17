package com.example.mobile

class CardsActivity : BaseSectionActivity() {

    override fun titleText() = "Карты"
    override fun actionText() = "Выпустить карту"

    override fun onAction() {
        runApi {
            val accs = ApiService.getList<Account>("accounts").orThrow()
            if (accs.isEmpty()) { DisplayConverters.toast(this, "Сначала открой счёт"); return@runApi }
            val labels = accs.map { "${it.accountNumber} · ${DisplayConverters.money(it.balance)} ${it.currency}" }
            Forms.show(this, "Новая карта", listOf(
                Forms.Field("account", "Счёт", options = labels)
            ), "Выпустить") { v ->
                val acc = accs[labels.indexOf(v["account"])]
                runApi {
                    ApiService.post<Card>("cards", NewCardDto(acc.id)).orThrow()
                    DisplayConverters.toast(this, "Карта выпущена")
                    reload()
                }
            }
        }
    }

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<Card>("cards").orThrow().map { c ->
            val active = c.status == "Active"
            Row(
                title = DisplayConverters.cardNumber(c.cardNumber),
                subtitle = "${c.cardHolder} · до ${c.expiryDate}",
                meta = "Счёт ${c.account?.accountNumber ?: c.accountId}",
                tag = if (active) "Активна" else "Заблокирована",
                tagColor = if (active) R.color.success else R.color.danger,
                action1 = if (active) "Заблокировать" else null,
                onAction1 = if (active) ({
                    runApi {
                        ApiService.patch<Card>("cards/${c.id}/block").orThrow()
                        DisplayConverters.toast(this, "Карта заблокирована")
                        reload()
                    }
                }) else null,
                action2 = if (SessionService.canDelete) "Удалить" else null,
                onAction2 = if (SessionService.canDelete) ({ confirmDelete("карту ${c.cardNumber}", "cards/${c.id}") }) else null
            )
        }
}