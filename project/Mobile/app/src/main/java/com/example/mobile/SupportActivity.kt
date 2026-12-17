package com.example.mobile

import android.os.Bundle
import android.view.View
import android.widget.Button
import android.widget.EditText
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.appcompat.widget.Toolbar
import androidx.lifecycle.lifecycleScope
import androidx.recyclerview.widget.LinearLayoutManager
import androidx.recyclerview.widget.RecyclerView
import kotlinx.coroutines.launch

class SupportActivity : AppCompatActivity() {

    private val ticketsAdapter = RowAdapter()
    private lateinit var etSubject: EditText
    private lateinit var etMessage: EditText
    private lateinit var tvState: TextView

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_support)

        val toolbar = findViewById<Toolbar>(R.id.toolbar)
        setSupportActionBar(toolbar)
        supportActionBar?.setDisplayHomeAsUpEnabled(true)
        toolbar.setNavigationOnClickListener { finish() }

        etSubject = findViewById(R.id.etSubject)
        etMessage = findViewById(R.id.etMessage)
        tvState = findViewById(R.id.tvSupportState)

        findViewById<RecyclerView>(R.id.rvTickets).apply {
            layoutManager = LinearLayoutManager(this@SupportActivity)
            adapter = ticketsAdapter
        }

        findViewById<Button>(R.id.btnSend).setOnClickListener { send() }
    }

    override fun onResume() {
        super.onResume()
        loadTickets()
    }

    private fun send() {
        val subject = etSubject.text.toString().trim()
        val message = etMessage.text.toString().trim()
        if (subject.isEmpty() || message.isEmpty()) { DisplayConverters.toast(this, "Заполни тему и сообщение"); return }
        lifecycleScope.launch {
            when (val r = ApiService.post<SupportTicket>("support", NewTicketDto(subject, message))) {
                is ApiResult.Success -> {
                    DisplayConverters.toast(this@SupportActivity, "Обращение отправлено")
                    etSubject.text.clear()
                    etMessage.text.clear()
                    loadTickets()
                }
                is ApiResult.Error -> DisplayConverters.toast(this@SupportActivity, r.message)
            }
        }
    }

    private fun loadTickets() {
        lifecycleScope.launch {
            when (val r = ApiService.getList<SupportTicket>("support")) {
                is ApiResult.Success -> {
                    tvState.visibility = if (r.data.isEmpty()) View.VISIBLE else View.GONE
                    tvState.text = "Обращений пока нет"
                    ticketsAdapter.submit(r.data.sortedByDescending { it.createdAt }.map { t ->
                        Row(
                            title = t.subject,
                            subtitle = t.message,
                            meta = "${DisplayConverters.date(t.createdAt)} · статус: ${t.status}",
                            tag = t.status,
                            tagColor = if (t.status == "Open") R.color.accent else R.color.success,
                            action2 = if (SessionService.canDelete) "Удалить" else null,
                            onAction2 = if (SessionService.canDelete) ({
                                DisplayConverters.confirm(this@SupportActivity, "Удаление", "Удалить обращение «${t.subject}»?") {
                                    lifecycleScope.launch {
                                        when (val d = ApiService.delete("support/${t.id}")) {
                                            is ApiResult.Success -> { DisplayConverters.toast(this@SupportActivity, "Удалено"); loadTickets() }
                                            is ApiResult.Error -> DisplayConverters.toast(this@SupportActivity, d.message)
                                        }
                                    }
                                }
                            }) else null
                        )
                    })
                }
                is ApiResult.Error -> { tvState.text = r.message; tvState.visibility = View.VISIBLE }
            }
        }
    }
}