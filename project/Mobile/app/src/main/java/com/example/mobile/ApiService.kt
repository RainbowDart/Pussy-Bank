package com.example.mobile

import com.google.gson.Gson
import com.google.gson.JsonParser
import com.google.gson.reflect.TypeToken
import kotlinx.coroutines.Dispatchers
import kotlinx.coroutines.withContext
import okhttp3.MediaType.Companion.toMediaType
import okhttp3.OkHttpClient
import okhttp3.Request
import okhttp3.RequestBody.Companion.toRequestBody
import java.io.IOException
import java.lang.reflect.Type
import java.util.concurrent.TimeUnit

sealed class ApiResult<out T> {
    data class Success<T>(val data: T) : ApiResult<T>()
    data class Error(val code: Int, val message: String) : ApiResult<Nothing>()
}

class ApiException(msg: String) : Exception(msg)

fun <T> ApiResult<T>.orThrow(): T = when (this) {
    is ApiResult.Success -> data
    is ApiResult.Error -> throw ApiException(message)
}

object ApiService {

    private const val BASE_URL = "http://10.0.2.2:5088/api/"

    private val JSON = "application/json; charset=utf-8".toMediaType()
    private val gson = Gson()
    private val client = OkHttpClient.Builder()
        .connectTimeout(10, TimeUnit.SECONDS)
        .readTimeout(20, TimeUnit.SECONDS)
        .build()

    suspend fun request(method: String, path: String, body: Any? = null): ApiResult<String> =
        withContext(Dispatchers.IO) {
            try {
                val token = SessionService.token
                val isAuthCall = path.startsWith("auth/")

                val b = Request.Builder().url(BASE_URL + path)
                token?.let { b.header("Authorization", "Bearer $it") }

                val rb = body?.let { gson.toJson(it).toRequestBody(JSON) }
                val empty = "".toRequestBody(JSON)
                when (method) {
                    "GET" -> b.get()
                    "POST" -> b.post(rb ?: empty)
                    "PUT" -> b.put(rb ?: empty)
                    "PATCH" -> b.patch(rb ?: empty)
                    "DELETE" -> if (rb != null) b.delete(rb) else b.delete()
                }

                client.newCall(b.build()).execute().use { resp ->
                    val text = resp.body?.string().orEmpty()
                    if (resp.isSuccessful) {
                        ApiResult.Success(text)
                    } else {
                        if (resp.code == 401 && token != null && !isAuthCall) {
                            SessionService.onSessionExpired()
                        }
                        ApiResult.Error(resp.code, extractError(resp.code, text))
                    }
                }
            } catch (e: IOException) {
                ApiResult.Error(0, "Сервер недоступен. Проверь, что сервер запущен и адрес верный.")
            } catch (e: Exception) {
                ApiResult.Error(0, e.message ?: "Неизвестная ошибка")
            }
        }

    suspend inline fun <reified T> get(path: String): ApiResult<T> =
        when (val r = request("GET", path)) {
            is ApiResult.Success -> parseJson(r.data, object : TypeToken<T>() {}.type)
            is ApiResult.Error -> r
        }

    suspend inline fun <reified T> getList(path: String): ApiResult<List<T>> =
        when (val r = request("GET", path)) {
            is ApiResult.Success -> parseJson(r.data, TypeToken.getParameterized(List::class.java, T::class.java).type)
            is ApiResult.Error -> r
        }

    suspend inline fun <reified T> post(path: String, body: Any? = null): ApiResult<T> =
        when (val r = request("POST", path, body)) {
            is ApiResult.Success -> parseJson(r.data, object : TypeToken<T>() {}.type)
            is ApiResult.Error -> r
        }

    suspend inline fun <reified T> put(path: String, body: Any? = null): ApiResult<T> =
        when (val r = request("PUT", path, body)) {
            is ApiResult.Success -> parseJson(r.data, object : TypeToken<T>() {}.type)
            is ApiResult.Error -> r
        }

    suspend inline fun <reified T> patch(path: String, body: Any? = null): ApiResult<T> =
        when (val r = request("PATCH", path, body)) {
            is ApiResult.Success -> parseJson(r.data, object : TypeToken<T>() {}.type)
            is ApiResult.Error -> r
        }

    suspend fun delete(path: String): ApiResult<Unit> = unit(request("DELETE", path))
    suspend fun postEmpty(path: String, body: Any? = null): ApiResult<Unit> = unit(request("POST", path, body))
    suspend fun putEmpty(path: String, body: Any? = null): ApiResult<Unit> = unit(request("PUT", path, body))

    fun unit(r: ApiResult<String>): ApiResult<Unit> = when (r) {
        is ApiResult.Success -> ApiResult.Success(Unit)
        is ApiResult.Error -> r
    }

    fun <T> parseJson(json: String, type: Type): ApiResult<T> = try {
        val data: T? = if (json.isBlank()) null else gson.fromJson(json, type)
        if (data == null) ApiResult.Error(0, "Пустой ответ сервера") else ApiResult.Success(data)
    } catch (e: Exception) {
        ApiResult.Error(0, "Ошибка разбора ответа сервера")
    }

    private fun extractError(code: Int, body: String): String {
        if (body.isBlank()) return when (code) {
            401 -> "Сессия истекла или неверные данные. Войди заново."
            403 -> "Недостаточно прав"
            404 -> "Не найдено"
            else -> "Ошибка сервера: HTTP $code"
        }
        return try {
            val el = JsonParser.parseString(body)
            when {
                el.isJsonPrimitive -> el.asString
                el.isJsonObject -> {
                    val obj = el.asJsonObject
                    val errors = obj.getAsJsonObject("errors")
                    if (errors != null) errors.entrySet().joinToString("\n") {
                        it.value.asJsonArray.joinToString { a -> a.asString }
                    } else obj.get("title")?.asString ?: body
                }
                else -> body
            }
        } catch (e: Exception) { body }
    }
}