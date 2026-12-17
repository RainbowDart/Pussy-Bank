package com.example.mobile

import android.os.Bundle
import android.view.View
import android.widget.ArrayAdapter
import android.widget.Button
import android.widget.EditText
import android.widget.Spinner
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.appcompat.widget.Toolbar
import androidx.core.content.ContextCompat
import androidx.lifecycle.lifecycleScope
import kotlinx.coroutines.launch

class TransfersActivity : AppCompatActivity() {

    private var accounts: List<Account> = emptyList()
    private lateinit var spinnerFrom: Spinner
    private lateinit var spinnerTo: Spinner
    private lateinit var etAmount: EditText
    private lateinit var tvResult: TextView
    private lateinit var btnTransfer: Button

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_transfers)

        val toolbar = findViewById<Toolbar>(R.id.toolbar)
        setSupportActionBar(toolbar)
        supportActionBar?.setDisplayHomeAsUpEnabled(true)
        toolbar.setNavigationOnClickListener { finish() }

        spinnerFrom = findViewById(R.id.spinnerFrom)
        spinnerTo = findViewById(R.id.spinnerTo)
        etAmount = findViewById(R.id.etAmount)
        tvResult = findViewById(R.id.tvResult)
        btnTransfer = findViewById(R.id.btnTransfer)
        btnTransfer.setOnClickListener { transfer() }
        loadAccounts()
    }

    private fun loadAccounts() {
        lifecycleScope.launch {
            when (val r = ApiService.getList<Account>("accounts")) {
                is ApiResult.Success -> {
                    accounts = r.data
                    val labels = accounts.map { "${it.accountNumber} · ${DisplayConverters.money(it.balance)} ${it.currency}" }
                    val adapter = ArrayAdapter(this@TransfersActivity, android.R.layout.simple_spinner_item, labels).apply {
                        setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item)
                    }
                    spinnerFrom.adapter = adapter
                    spinnerTo.adapter = adapter
                    if (accounts.isEmpty()) showResult("Нет счетов. Открой счёт в разделе «Счета».", false)
                }
                is ApiResult.Error -> showResult(r.message, false)
            }
        }
    }

    private fun transfer() {
        val amount = InputParser.decimal(etAmount.text.toString())
        if (accounts.isEmpty()) { showResult("Нет доступных счетов.", false); return }
        val from = accounts.getOrNull(spinnerFrom.selectedItemPosition)
        val to = accounts.getOrNull(spinnerTo.selectedItemPosition)
        if (from == null || to == null) { showResult("Выбери счета.", false); return }
        if (from.id == to.id) { showResult("Нельзя перевести на тот же счёт.", false); return }
        if (amount == null || amount <= 0) { showResult("Введи корректную сумму.", false); return }

        btnTransfer.isEnabled = false
        lifecycleScope.launch {
            val r = ApiService.post<TransferResult>("transfers", TransferDto(from.id, to.id, amount))
            btnTransfer.isEnabled = true
            when (r) {
                is ApiResult.Success -> {
                    showResult("${r.data.message}\nБаланс отправителя: ${DisplayConverters.money(r.data.fromBalance)} ${from.currency}", true)
                    etAmount.text.clear()
                    loadAccounts()
                }
                is ApiResult.Error -> showResult(r.message, false)
            }
        }
    }

    private fun showResult(msg: String, ok: Boolean) {
        tvResult.text = msg
        tvResult.setTextColor(ContextCompat.getColor(this, if (ok) R.color.success else R.color.danger))
        tvResult.visibility = View.VISIBLE
    }
}