package com.example.mobile

import android.os.Bundle
import android.view.View
import android.widget.Button
import android.widget.ProgressBar
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.appcompat.widget.Toolbar
import androidx.lifecycle.lifecycleScope
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import kotlinx.coroutines.launch

abstract class BaseSectionActivity : AppCompatActivity() {

    private lateinit var adapter: RowAdapter
    private lateinit var progress: ProgressBar
    private lateinit var tvState: TextView
    private lateinit var tvCount: TextView
    private lateinit var btnRetry: Button

    abstract fun titleText(): String
    open fun actionText(): String? = null
    open fun onAction() {}
    abstract suspend fun loadRows(): List<Row>

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_list)

        val toolbar = findViewById<Toolbar>(R.id.toolbar)
        setSupportActionBar(toolbar)
        supportActionBar?.title = titleText()
        supportActionBar?.subtitle = "P-BANK"
        supportActionBar?.setDisplayHomeAsUpEnabled(true)
        toolbar.setNavigationOnClickListener { finish() }

        val btnAction = findViewById<Button>(R.id.btnAction)
        actionText()?.let {
            btnAction.text = it
            btnAction.visibility = View.VISIBLE
            btnAction.setOnClickListener { onAction() }
        }

        adapter = RowAdapter()
        findViewById<RecyclerView>(R.id.rv).apply {
            layoutManager = LinearLayoutManager(this@BaseSectionActivity)
            adapter = this@BaseSectionActivity.adapter
        }
        progress = findViewById(R.id.progress)
        tvState = findViewById(R.id.tvState)
        tvCount = findViewById(R.id.tvCount)
        btnRetry = findViewById(R.id.btnRetry)
        btnRetry.setOnClickListener { reload() }
    }

    override fun onResume() {
        super.onResume()
        if (!isFinishing) reload()
    }

    protected fun reload() {
        progress.visibility = View.VISIBLE
        tvState.visibility = View.GONE
        btnRetry.visibility = View.GONE
        tvCount.text = "Загрузка…"
        lifecycleScope.launch {
            try {
                val rows = loadRows()
                progress.visibility = View.GONE
                adapter.submit(rows)
                tvCount.text = "Записей: ${rows.size}"
                if (rows.isEmpty()) {
                    tvState.text = "Здесь пока пусто.\nДанные появятся после первой операции."
                    tvState.visibility = View.VISIBLE
                }
            } catch (e: Exception) {
                progress.visibility = View.GONE
                adapter.submit(emptyList())
                tvCount.text = "Нет данных"
                tvState.text = e.message ?: "Ошибка загрузки"
                tvState.visibility = View.VISIBLE
                btnRetry.visibility = View.VISIBLE
            }
        }
    }

    protected fun runApi(block: suspend () -> Unit) {
        lifecycleScope.launch {
            try { block() }
            catch (e: Exception) { DisplayConverters.toast(this@BaseSectionActivity, e.message ?: "Ошибка") }
        }
    }

    protected fun confirmDelete(what: String, path: String) {
        DisplayConverters.confirm(this, "Удаление", "Удалить $what?") {
            runApi {
                ApiService.delete(path).orThrow()
                DisplayConverters.toast(this, "Удалено")
                reload()
            }
        }
    }
}
