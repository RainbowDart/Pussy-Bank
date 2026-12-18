package com.example.mobile

import android.os.Bundle
import android.view.View
import android.widget.Button
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.appcompat.widget.Toolbar
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import kotlinx.coroutines.launch

class StocksActivity : AppCompatActivity() {

    private val stocksAdapter = RowAdapter()
    private val portfolioAdapter = RowAdapter()
    private lateinit var tvStocksState: TextView
    private lateinit var tvPortfolioState: TextView
    private lateinit var tvTotalInvested: TextView
    private lateinit var tvTotalCurrent: TextView
    private lateinit var tvTotalProfit: TextView

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_stocks)

        val toolbar = findViewById<Toolbar>(R.id.toolbar)
        setSupportActionBar(toolbar)
        supportActionBar?.setDisplayHomeAsUpEnabled(true)
        toolbar.setNavigationOnClickListener { finish() }

        tvStocksState = findViewById(R.id.tvStocksState)
        tvPortfolioState = findViewById(R.id.tvPortfolioState)
        tvTotalInvested = findViewById(R.id.tvTotalInvested)
        tvTotalCurrent = findViewById(R.id.tvTotalCurrent)
        tvTotalProfit = findViewById(R.id.tvTotalProfit)

        findViewById<RecyclerView>(R.id.rvStocks).apply {
            layoutManager = LinearLayoutManager(this@StocksActivity)
            adapter = stocksAdapter
            isNestedScrollingEnabled = false
        }
        findViewById<RecyclerView>(R.id.rvPortfolio).apply {
            layoutManager = LinearLayoutManager(this@StocksActivity)
            adapter = portfolioAdapter
            isNestedScrollingEnabled = false
        }

        val btnAdd = findViewById<Button>(R.id.btnAddStock)
        if (SessionService.isAdmin) {
            btnAdd.visibility = View.VISIBLE
            btnAdd.setOnClickListener { addStock() }
        }
    }

    override fun onResume() {
        super.onResume()
        loadStocks()
        loadPortfolio()
    }

    private fun runApi(block: suspend () -> Unit) {
        lifecycleScope.launch {
            try { block() } catch (e: Exception) { DisplayConverters.toast(this@StocksActivity, e.message ?: "Ошибка") }
        }
    }

    private fun loadStocks() {
        lifecycleScope.launch {
            when (val r = ApiService.getList<Stock>("stocks")) {
                is ApiResult.Success -> {
                    tvStocksState.visibility = if (r.data.isEmpty()) View.VISIBLE else View.GONE
                    tvStocksState.text = "Акции не найдены"
                    stocksAdapter.submit(r.data.map { s ->
                        Row(
                            title = "${s.ticker} — ${s.companyName}",
                            subtitle = "Цена ${DisplayConverters.money(s.price)} ₽",
                            meta = "Обновлено ${DisplayConverters.date(s.updatedAt)}",
                            action1 = "Купить",
                            onAction1 = { buy(s.id, s.ticker) },
                            action2 = if (SessionService.canDelete) "Удалить" else null,
                            onAction2 = if (SessionService.canDelete) ({
                                DisplayConverters.confirm(this@StocksActivity, "Удаление", "Удалить акцию ${s.ticker}?") {
                                    runApi {
                                        ApiService.delete("stocks/${s.id}").orThrow()
                                        DisplayConverters.toast(this@StocksActivity, "Удалено")
                                        loadStocks()
                                    }
                                }
                            }) else null
                        )
                    })
                }
                is ApiResult.Error -> { tvStocksState.text = r.message; tvStocksState.visibility = View.VISIBLE }
            }
        }
    }

    private fun loadPortfolio() {
        lifecycleScope.launch {
            when (val r = ApiService.get<PortfolioResponse>("stocks/portfolio")) {
                is ApiResult.Success -> {
                    val p = r.data
                    tvTotalInvested.text = "Вложено: ${DisplayConverters.money(p.totalInvested)} ₽"
                    tvTotalCurrent.text = "Текущая стоимость: ${DisplayConverters.money(p.totalCurrent)} ₽"
                    tvTotalProfit.text = "Прибыль: ${if (p.totalProfit >= 0) "+" else ""}${DisplayConverters.money(p.totalProfit)} ₽"
                    tvTotalProfit.setTextColor(
                        ContextCompat.getColor(this@StocksActivity, if (p.totalProfit >= 0) R.color.success else R.color.danger)
                    )

                    tvPortfolioState.visibility = if (p.items.isEmpty()) View.VISIBLE else View.GONE
                    tvPortfolioState.text = "Портфель пуст"
                    portfolioAdapter.submit(p.items.map { it ->
                        Row(
                            title = "${it.ticker ?: "Акция #${it.stockId}"} · ${it.quantity} шт",
                            subtitle = "Средняя ${DisplayConverters.money(it.averagePrice)} ₽ · текущая ${DisplayConverters.money(it.currentPrice)} ₽",
                            meta = "Стоимость ${DisplayConverters.money(it.currentValue)} ₽",
                            tag = (if (it.profit >= 0) "+" else "") + DisplayConverters.money(it.profit) + " ₽",
                            tagColor = if (it.profit >= 0) R.color.success else R.color.danger,
                            action1 = "Купить ещё",
                            onAction1 = { buy(it.stockId, it.ticker ?: "#${it.stockId}") },
                            action2 = if (SessionService.canDelete) "Удалить" else null,
                            onAction2 = if (SessionService.canDelete) ({
                                DisplayConverters.confirm(this@StocksActivity, "Удаление", "Удалить запись портфеля?") {
                                    runApi {
                                        ApiService.delete("stocks/portfolio/${it.id}").orThrow()
                                        DisplayConverters.toast(this@StocksActivity, "Удалено")
                                        loadPortfolio()
                                    }
                                }
                            }) else null
                        )
                    })
                }
                is ApiResult.Error -> { tvPortfolioState.text = r.message; tvPortfolioState.visibility = View.VISIBLE }
            }
        }
    }

    private fun buy(stockId: Int, ticker: String) {
        runApi {
            val own = ApiService.getList<Account>("accounts").orThrow().filter { it.userId == SessionService.userId }
            if (own.isEmpty()) {
                DisplayConverters.toast(this@StocksActivity, "Нет своего счёта для покупки")
                return@runApi
            }
            val labels = own.map { "${it.accountNumber} · ${DisplayConverters.money(it.balance)} ${it.currency}" }
            Forms.show(this@StocksActivity, "Купить $ticker", listOf(
                Forms.Field("account", "Счёт списания", options = labels),
                Forms.Field("qty", "Количество", number = true, default = "1")
            ), "Купить") { v ->
                val acc = own[labels.indexOf(v["account"])]
                val qty = InputParser.positiveInt(v["qty"])
                if (qty == null) {
                    DisplayConverters.toast(this@StocksActivity, "Введи количество")
                } else {
                    runApi {
                        val res = ApiService.post<BuyResult>("stocks/buy", BuyStockDto(stockId, acc.id, qty)).orThrow()
                        DisplayConverters.toast(this@StocksActivity, res.message)
                        loadStocks()
                        loadPortfolio()
                    }
                }
            }
        }
    }

    private fun addStock() {
        Forms.show(this, "Новая акция", listOf(
            Forms.Field("ticker", "Тикер"),
            Forms.Field("name", "Название компании"),
            Forms.Field("price", "Цена", number = true)
        ), "Добавить") { v ->
            val price = InputParser.decimal(v["price"])
            if (price == null || price <= 0) {
                DisplayConverters.toast(this, "Введи цену")
            } else {
                runApi {
                    ApiService.post<Stock>("stocks", Stock(ticker = v["ticker"]!!, companyName = v["name"]!!, price = price)).orThrow()
                    DisplayConverters.toast(this@StocksActivity, "Акция добавлена")
                    loadStocks()
                }
            }
        }
    }
}