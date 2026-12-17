package com.example.mobile

import android.os.Bundle

class AdminActivity : BaseSectionActivity() {

    override fun onCreate(savedInstanceState: Bundle?) {
        super.onCreate(savedInstanceState)
        if (!SessionService.isAdmin) { finish(); return }
    }

    override fun titleText() = "Админ-панель"

    override suspend fun loadRows(): List<Row> =
        ApiService.getList<User>("users").orThrow().map { u ->
            Row(
                title = "${u.fullName} · #${u.id}",
                subtitle = u.email,
                meta = "Зарегистрирован ${DisplayConverters.date(u.createdAt)}",
                tag = DisplayConverters.roleLabel(u.role),
                tagColor = when (u.role) {
                    "Admin" -> R.color.accent
                    "Employee" -> R.color.primary
                    else -> R.color.muted
                },
                action1 = "Изменить роль",
                onAction1 = { changeRole(u) }
            )
        }

    private fun changeRole(u: User) {
        if (u.id == SessionService.userId) { DisplayConverters.toast(this, "Свою роль менять нельзя"); return }
        Forms.show(this, "Роль: ${u.fullName}", listOf(
            Forms.Field("role", "Роль", options = listOf("User", "Employee", "Admin"), default = u.role)
        ), "Сохранить") { v ->
            runApi {
                ApiService.patch<User>("users/${u.id}/role", RoleDto(v["role"]!!)).orThrow()
                DisplayConverters.toast(this, "Роль обновлена")
                reload()
            }
        }
    }
}