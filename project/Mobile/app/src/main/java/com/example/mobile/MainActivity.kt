package com.example.mobile

import android.content.Intent
import android.os.Bundle
import android.widget.Button
import android.widget.TextView
import androidx.appcompat.app.ActionBarDrawerToggle
import androidx.appcompat.app.AppCompatActivity
import androidx.appcompat.app.AppCompatDelegate
import androidx.appcompat.widget.SwitchCompat
import androidx.appcompat.widget.Toolbar
import androidx.drawerlayout.widget.DrawerLayout
import androidx.lifecycle.lifecycleScope
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import com.google.android.material.navigation.NavigationView
import kotlinx.coroutines.launch

class MainActivity : AppCompatActivity() {

    private lateinit var drawer: DrawerLayout
    private lateinit var recentAdapter: RowAdapter
    private lateinit var tvTotal: TextView
    private lateinit var tvCounts: TextView
    private lateinit var btnRefresh: Button
    private lateinit var btnTheme: Button
    private lateinit var swTheme: SwitchCompat

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        if (!SessionService.isLoggedIn) {
            startActivity(Intent(this, LoginActivity::class.java))
            finish()
            return
        }
        setContentView(R.layout.activity_main)

        val toolbar = findViewById<Toolbar>(R.id.toolbar)
        setSupportActionBar(toolbar)
        supportActionBar?.title = "P-BANK"
        supportActionBar?.subtitle = "Обзор"

        drawer = findViewById(R.id.drawer)
        val toggle = ActionBarDrawerToggle(this, drawer, toolbar, R.string.nav_open, R.string.nav_close)
        drawer.addDrawerListener(toggle)
        toggle.syncState()

        val nav = findViewById<NavigationView>(R.id.nav)
        nav.menu.findItem(R.id.nav_admin).isVisible = SessionService.isAdmin
        nav.setNavigationItemSelectedListener { item ->
            val cls = when (item.itemId) {
                R.id.nav_accounts -> AccountsActivity::class.java
                R.id.nav_cards -> CardsActivity::class.java
                R.id.nav_transfers -> TransfersActivity::class.java
                R.id.nav_credits -> CreditsActivity::class.java
                R.id.nav_transactions -> TransactionsActivity::class.java
                R.id.nav_cashbacks -> CashbacksActivity::class.java
                R.id.nav_stocks -> StocksActivity::class.java
                R.id.nav_support -> SupportActivity::class.java
                R.id.nav_admin -> AdminActivity::class.java
                else -> null
            }
            drawer.closeDrawers()
            cls?.let { startActivity(Intent(this, it)) }
            true
        }

        val header = nav.getHeaderView(0)
        header.findViewById<TextView>(R.id.tvUserName).text =
            SessionService.fullName.ifEmpty { SessionService.email }
        header.findViewById<TextView>(R.id.tvUserEmail).text = SessionService.email
        header.findViewById<TextView>(R.id.tvRole).text = DisplayConverters.roleLabel(SessionService.role)

        swTheme = header.findViewById(R.id.swTheme)
        swTheme.isChecked = SessionService.darkTheme
        swTheme.setOnCheckedChangeListener { _, checked -> applyTheme(checked) }

        header.findViewById<Button>(R.id.btnLogout).setOnClickListener {
            SessionService.logout()
            startActivity(Intent(this, LoginActivity::class.java).apply {
                flags = Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TASK
            })
            finish()
        }

        btnTheme = findViewById(R.id.btnTheme)
        syncThemeLabel()
        btnTheme.setOnClickListener { applyTheme(!SessionService.darkTheme) }

        tvTotal = findViewById(R.id.tvTotal)
        tvCounts = findViewById(R.id.tvCounts)
        btnRefresh = findViewById(R.id.btnRefresh)
        btnRefresh.setOnClickListener { loadOverview() }

        recentAdapter = RowAdapter()
        findViewById<RecyclerView>(R.id.rvRecent).apply {
            layoutManager = LinearLayoutManager(this@MainActivity)
            adapter = recentAdapter
            isNestedScrollingEnabled = false
        }
        loadOverview()
    }

    private fun applyTheme(dark: Boolean) {
        if (SessionService.darkTheme == dark) return
        SessionService.darkTheme = dark
        AppCompatDelegate.setDefaultNightMode(
            if (dark) AppCompatDelegate.MODE_NIGHT_YES else AppCompatDelegate.MODE_NIGHT_NO
        )
    }

    private fun syncThemeLabel() {
        btnTheme.text = if (SessionService.darkTheme) "Тема: тёмная" else "Тема: светлая"
    }

    private fun loadOverview() {
        btnRefresh.isEnabled = false
        tvTotal.text = "Загрузка…"
        tvCounts.text = ""
        lifecycleScope.launch {
            val accounts = ApiService.getList<Account>("accounts")
            val cards = ApiService.getList<Card>("cards")
            val credits = ApiService.getList<Credit>("credits")
            val tx = ApiService.getList<Transaction>("transactions")
            btnRefresh.isEnabled = true

            if (accounts is ApiResult.Success) {
                val totals = accounts.data.groupBy { it.currency }
                    .map { (cur, list) ->
                        DisplayConverters.money(list.sumOf { it.balance }) + " " + DisplayConverters.symbol(cur)
                    }
                tvTotal.text = if (totals.isEmpty()) "0,00 ₽" else totals.joinToString("   ·   ")
                val nCards = (cards as? ApiResult.Success)?.data?.size ?: 0
                val nCredits = (credits as? ApiResult.Success)?.data?.size ?: 0
                tvCounts.text = "Счетов: ${accounts.data.size}   ·   Карт: $nCards   ·   Кредитов: $nCredits"
            } else {
                tvTotal.text = "—"
                tvCounts.text = (accounts as ApiResult.Error).message
            }

            if (tx is ApiResult.Success) {
                recentAdapter.submit(tx.data.sortedByDescending { it.date }.take(5).map { t ->
                    Row(
                        title = DisplayConverters.money(t.amount) + " " +
                            DisplayConverters.symbol(t.fromAccount?.currency ?: "RUB"),
                        subtitle = "${t.fromAccount?.accountNumber ?: t.fromAccountId} → " +
                            (t.toAccount?.accountNumber ?: t.toAccountId),
                        meta = DisplayConverters.date(t.date),
                        tag = if (t.type == "Transfer") "Перевод" else t.type,
                        tagColor = R.color.accent
                    )
                })
            } else {
                recentAdapter.submit(emptyList())
            }
        }
    }
}
