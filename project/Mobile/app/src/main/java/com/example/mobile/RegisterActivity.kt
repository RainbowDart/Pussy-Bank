package com.example.mobile

import android.content.Intent
import android.os.Bundle
import android.text.InputFilter
import android.text.InputType
import android.view.View
import android.widget.Button
import android.widget.EditText
import android.widget.TextView
import androidx.appcompat.app.AppCompatActivity
import androidx.lifecycle.lifecycleScope
import kotlinx.coroutines.launch

class RegisterActivity : AppCompatActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        SessionService.init(applicationContext)
        setContentView(R.layout.activity_register)

        val etFullName = findViewById<EditText>(R.id.etFullName)
        val etEmail = findViewById<EditText>(R.id.etEmail)
        val etPassword = findViewById<EditText>(R.id.etPassword)
        val btnRegister = findViewById<Button>(R.id.btnRegister)
        val tvError = findViewById<TextView>(R.id.tvError)

        etFullName.inputType = InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_CAP_WORDS
        etFullName.filters = arrayOf<InputFilter>(InputFilter.LengthFilter(120))

        btnRegister.setOnClickListener {
            val fullName = etFullName.text.toString().trim()
            val email = etEmail.text.toString().trim()
            val password = etPassword.text.toString()
            if (fullName.isEmpty() || email.isEmpty() || password.isEmpty()) {
                tvError.text = "Заполни все поля"
                tvError.visibility = View.VISIBLE
                return@setOnClickListener
            }
            btnRegister.isEnabled = false
            tvError.visibility = View.GONE

            lifecycleScope.launch {
                val dto = RegisterDto(email, password, fullName)
                when (val res = ApiService.post<User>("auth/register", dto)) {
                    is ApiResult.Success -> {
                        DisplayConverters.toast(this@RegisterActivity, "Код подтверждения отправлен на $email")
                        startActivity(
                            Intent(this@RegisterActivity, ConfirmActivity::class.java)
                                .putExtra(ConfirmActivity.EXTRA_EMAIL, email)
                        )
                        finish()
                    }
                    is ApiResult.Error -> {
                        btnRegister.isEnabled = true
                        tvError.text = res.message
                        tvError.visibility = View.VISIBLE
                    }
                }
            }
        }

        findViewById<View>(R.id.tvGoLogin).setOnClickListener { finish() }
    }
}