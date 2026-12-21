package com.example.mobile

import android.content.Context
import android.content.Intent
import android.content.SharedPreferences
import android.os.Handler
import android.os.Looper
import android.util.Base64
import org.json.JSONObject

object SessionService {

    const val EXTRA_SESSION_EXPIRED = "session_expired"

    private const val PREFS = "pbank_prefs"
    private lateinit var prefs: SharedPreferences
    private lateinit var appContext: Context

    @Volatile
    private var expiryHandled = false

    fun init(context: Context) {
        if (!::prefs.isInitialized) {
            appContext = context.applicationContext
            prefs = appContext.getSharedPreferences(PREFS, Context.MODE_PRIVATE)
        }
    }

    val token: String? get() = prefs.getString("token", null)
    val role: String get() = prefs.getString("role", "User") ?: "User"
    val userId: Int get() = prefs.getInt("userId", 0)
    val email: String get() = prefs.getString("email", "") ?: ""
    val fullName: String get() = prefs.getString("fullName", "") ?: ""

    val isLoggedIn: Boolean get() {
        if (token.isNullOrEmpty()) return false
        val exp = prefs.getLong("exp", 0L)
        return exp == 0L || exp * 1000 > System.currentTimeMillis()
    }

    val isAdmin: Boolean get() = role == "Admin"
    val isEmployee: Boolean get() = role == "Employee"
    val isEmployeeOrAdmin: Boolean get() = role == "Employee" || role == "Admin"
    val canDelete: Boolean get() = isAdmin

    var darkTheme: Boolean
        get() = prefs.getBoolean("darkTheme", true)
        set(value) { prefs.edit().putBoolean("darkTheme", value).apply() }

    fun saveAuth(auth: AuthResponse) {
        val claims = parseJwt(auth.token)
        prefs.edit()
            .putString("token", auth.token)
            .putString("role", auth.role)
            .putInt("userId", claims?.claim("nameid", C_ID)?.toIntOrNull() ?: 0)
            .putString("email", claims?.claim("email", C_EMAIL))
            .putString("fullName", claims?.claim("unique_name", C_NAME))
            .putLong("exp", claims?.optLong("exp") ?: 0L)
            .apply()
        expiryHandled = false
    }

    fun logout() {
        prefs.edit()
            .remove("token").remove("role").remove("userId")
            .remove("email").remove("fullName").remove("exp")
            .apply()
    }

    fun onSessionExpired() {
        if (expiryHandled) return
        expiryHandled = true
        logout()
        val main = Handler(Looper.getMainLooper())
        main.post {
            appContext.startActivity(
                Intent(appContext, LoginActivity::class.java).apply {
                    flags = Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_CLEAR_TASK
                    putExtra(EXTRA_SESSION_EXPIRED, true)
                }
            )
            main.postDelayed({ expiryHandled = false }, 1500L)
        }
    }

    private const val C_ID = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/nameidentifier"
    private const val C_EMAIL = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress"
    private const val C_NAME = "http://schemas.xmlsoap.org/ws/2005/05/identity/claims/name"

    private fun parseJwt(token: String): JSONObject? = try {
        val parts = token.split(".")
        if (parts.size < 2) null
        else JSONObject(String(Base64.decode(parts[1], Base64.URL_SAFE or Base64.NO_WRAP), Charsets.UTF_8))
    } catch (e: Exception) { null }

    private fun JSONObject.claim(shortKey: String, uriKey: String): String? =
        optString(shortKey).ifEmpty { optString(uriKey) }.ifEmpty { null }
}