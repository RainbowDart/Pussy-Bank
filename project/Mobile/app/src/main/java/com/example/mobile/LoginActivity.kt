package com.example.mobile

import android.content.Intent
import android.os.Bundle
import android.view.View
import android.widget.Button
import android.widget.EditText
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.lifecycle.lifecycleScope
import kotlinx.coroutines.launch

class LoginActivity : AppCompatActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        if (SessionService.isLoggedIn) { goMain(); return }
        setContentView(R.layout.activity_login)

        val etEmail = findViewById<EditText>(R.id.etEmail)
        val etPassword = findViewById<EditText>(R.id.etPassword)
        val btnLogin = findViewById<Button>(R.id.btnLogin)
        val tvError = findViewById<TextView>(R.id.tvError)

        btnLogin.setOnClickListener {
            val email = etEmail.text.toString().trim()
            val password = etPassword.text.toString()
            if (email.isEmpty() || password.isEmpty()) {
                tvError.text = "Заполни email и пароль"
                tvError.visibility = View.VISIBLE
                return@setOnClickListener
            }
            btnLogin.isEnabled = false
            tvError.visibility = View.GONE
            lifecycleScope.launch {
                when (val res = ApiService.post<AuthResponse>("auth/login", LoginDto(email, password))) {
                    is ApiResult.Success -> { SessionService.saveAuth(res.data); goMain() }
                    is ApiResult.Error -> {
                        btnLogin.isEnabled = true
                        tvError.text = res.message
                        tvError.visibility = View.VISIBLE
                    }
                }
            }
        }

        findViewById<TextView>(R.id.tvGoRegister).setOnClickListener {
            startActivity(Intent(this, RegisterActivity::class.java))
        }
    }

    private fun goMain() {
        startActivity(Intent(this, MainActivity::class.java))
        finish()
    }
}