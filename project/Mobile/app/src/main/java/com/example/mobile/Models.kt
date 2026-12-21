package com.example.mobile

data class User(
    val id: Int = 0, val email: String = "", val passwordHash: String = "",
    val fullName: String = "", val role: String = "User", val createdAt: String = ""
)

data class Account(
    val id: Int = 0, val userId: Int = 0, val accountNumber: String = "",
    val balance: Double = 0.0, val currency: String = "RUB", val type: String = "Debit",
    val createdAt: String = "", val user: User? = null
)

data class Card(
    val id: Int = 0, val accountId: Int = 0, val cardNumber: String = "",
    val cardHolder: String = "", val expiryDate: String = "", val cvv: String = "",
    val status: String = "Active", val account: Account? = null
)

data class Credit(
    val id: Int = 0, val userId: Int = 0, val amount: Double = 0.0,
    val interestRate: Double = 0.0, val termMonths: Int = 0, val monthlyPayment: Double = 0.0,
    val remainingDebt: Double = 0.0, val status: String = "", val issuedAt: String = ""
)

data class Transaction(
    val id: Int = 0, val fromAccountId: Int = 0, val toAccountId: Int = 0,
    val amount: Double = 0.0, val date: String = "", val type: String = "",
    val fromAccount: Account? = null, val toAccount: Account? = null
)

data class CashbackCategory(val id: Int = 0, val name: String = "", val percent: Double = 0.0)

data class Cashback(
    val id: Int = 0, val userId: Int = 0, val categoryId: Int = 0,
    val balance: Double = 0.0, val lastUpdated: String = "", val category: CashbackCategory? = null
)

data class Stock(
    val id: Int = 0, val ticker: String = "", val companyName: String = "",
    val price: Double = 0.0, val updatedAt: String = ""
)

data class UserStock(
    val id: Int = 0, val userId: Int = 0, val stockId: Int = 0,
    val quantity: Int = 0, val averagePrice: Double = 0.0,
    val purchasedAt: String = "", val stock: Stock? = null
)

data class SupportTicket(
    val id: Int = 0, val userId: Int = 0, val subject: String = "",
    val message: String = "", val status: String = "Open", val createdAt: String = ""
)

data class PortfolioItem(
    val id: Int = 0, val stockId: Int = 0, val ticker: String? = null,
    val companyName: String? = null, val quantity: Int = 0, val averagePrice: Double = 0.0,
    val currentPrice: Double = 0.0, val currentValue: Double = 0.0, val profit: Double = 0.0
)

data class PortfolioResponse(
    val items: List<PortfolioItem> = emptyList(),
    val totalInvested: Double = 0.0,
    val totalCurrent: Double = 0.0,
    val totalProfit: Double = 0.0
)


data class LoginDto(val email: String, val password: String)
data class RegisterDto(val email: String, val password: String, val fullName: String)
data class AuthResponse(val token: String = "", val role: String = "")

data class ConfirmDto(val email: String, val code: String)
data class ResendDto(val email: String)

data class NewAccountDto(val balance: Double, val currency: String = "RUB", val type: String = "Debit")
data class NewCardDto(val accountId: Int)
data class TransferDto(val fromAccountId: Int, val toAccountId: Int, val amount: Double)
data class TransferResult(val message: String = "", val fromBalance: Double = 0.0, val toBalance: Double = 0.0)
data class CreditDto(val amount: Double, val interestRate: Double, val termMonths: Int)
data class CashbackDto(val categoryId: Int, val balance: Double)
data class NewTicketDto(val subject: String, val message: String)
data class RoleDto(val role: String)
data class BuyStockDto(val stockId: Int, val accountId: Int, val quantity: Int)
data class BuyResult(val message: String = "", val total: Double = 0.0, val balance: Double = 0.0)