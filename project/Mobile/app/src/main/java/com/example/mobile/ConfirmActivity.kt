package com.example.mobile

import android.os.Bundle
import android.os.CountDownTimer
import android.view.View
import android.widget.Button
import android.widget.EditText
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.lifecycle.lifecycleScope
import kotlinx.coroutines.launch

class ConfirmActivity : AppCompatActivity() {

    private var email: String = ""
    private var timer: CountDownTimer? = null

    private lateinit var etCode: EditText
    private lateinit var btnConfirm: Button
    private lateinit var btnResend: Button
    private lateinit var tvError: TextView

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_confirm)

        email = intent.getStringExtra(EXTRA_EMAIL)?.trim().orEmpty()

        findViewById<TextView>(R.id.tvEmailHint).text =
            if (email.isEmpty()) "Введите код из письма"
            else "Мы отправили код на адрес $email"

        etCode = findViewById(R.id.etCode)
        btnConfirm = findViewById(R.id.btnConfirm)
        btnResend = findViewById(R.id.btnResend)
        tvError = findViewById(R.id.tvError)

        btnConfirm.setOnClickListener { confirm() }
        btnResend.setOnClickListener { resend() }
        findViewById<TextView>(R.id.tvBackToLogin).setOnClickListener { finish() }

        startTimer()
    }

    private fun confirm() {
        val code = etCode.text.toString().trim()
        if (email.isEmpty()) { showError("Не указан email. Вернитесь ко входу."); return }
        if (code.isEmpty()) { showError("Введите код из письма"); return }

        btnConfirm.isEnabled = false
        tvError.visibility = View.GONE
        lifecycleScope.launch {
            when (val r = ApiService.postEmpty("auth/confirm", ConfirmDto(email, code))) {
                is ApiResult.Success -> {
                    DisplayConverters.toast(this@ConfirmActivity, "Email подтверждён. Теперь войдите.")
                    finish()
                }
                is ApiResult.Error -> {
                    btnConfirm.isEnabled = true
                    showError(r.message)
                }
            }
        }
    }

    private fun resend() {
        if (email.isEmpty()) { showError("Не указан email. Вернитесь ко входу."); return }
        btnResend.isEnabled = false
        tvError.visibility = View.GONE
        lifecycleScope.launch {
            when (val r = ApiService.postEmpty("auth/resend", ResendDto(email))) {
                is ApiResult.Success -> {
                    DisplayConverters.toast(this@ConfirmActivity, "Код отправлен повторно")
                    startTimer()
                }
                is ApiResult.Error -> {
                    btnResend.isEnabled = true
                    showError(r.message)
                }
            }
        }
    }

    private fun startTimer() {
        timer?.cancel()
        btnResend.isEnabled = false
        timer = object : CountDownTimer(RESEND_MS, 1000L) {
            override fun onTick(msLeft: Long) {
                val sec = (msLeft / 1000L).toInt() + 1
                btnResend.text = "Отправить код повторно ($sec)"
            }
            override fun onFinish() {
                btnResend.text = "Отправить код повторно"
                btnResend.isEnabled = true
            }
        }.start()
    }

    private fun showError(msg: String) {
        tvError.text = msg
        tvError.visibility = View.VISIBLE
    }

    override fun onDestroy() {
        timer?.cancel()
        timer = null
        super.onDestroy()
    }

    companion object {
        const val EXTRA_EMAIL = "email"
        private const val RESEND_MS = 30_000L
    }
}