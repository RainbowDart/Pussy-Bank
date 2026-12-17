using System.Runtime.Serialization;

namespace Desktop.Models
{
    [DataContract]
    public class CreateAccountRequest
    {
        [DataMember(Name = "balance")]
        public decimal Balance { get; set; }

        [DataMember(Name = "currency")]
        public string Currency { get; set; } = "RUB";

        [DataMember(Name = "type")]
        public string Type { get; set; } = "Debit";
    }

    [DataContract]
    public class CreateCardRequest
    {
        [DataMember(Name = "accountId")]
        public int AccountId { get; set; }
    }

    [DataContract]
    public class TransferRequest
    {
        [DataMember(Name = "fromAccountId")]
        public int FromAccountId { get; set; }

        [DataMember(Name = "toAccountId")]
        public int ToAccountId { get; set; }

        [DataMember(Name = "amount")]
        public decimal Amount { get; set; }
    }

    [DataContract]
    public class TransferResult
    {
        [DataMember(Name = "message")]
        public string Message { get; set; } = string.Empty;

        [DataMember(Name = "fromBalance")]
        public decimal FromBalance { get; set; }

        [DataMember(Name = "toBalance")]
        public decimal ToBalance { get; set; }
    }

    [DataContract]
    public class CreditRequest
    {
        [DataMember(Name = "amount")]
        public decimal Amount { get; set; }

        [DataMember(Name = "interestRate")]
        public decimal InterestRate { get; set; }

        [DataMember(Name = "termMonths")]
        public int TermMonths { get; set; }
    }

    [DataContract]
    public class CashbackRequest
    {
        [DataMember(Name = "categoryId")]
        public int CategoryId { get; set; }

        [DataMember(Name = "balance")]
        public decimal Balance { get; set; }
    }

    [DataContract]
    public class CreateStockRequest
    {
        [DataMember(Name = "ticker")]
        public string Ticker { get; set; } = string.Empty;

        [DataMember(Name = "companyName")]
        public string CompanyName { get; set; } = string.Empty;

        [DataMember(Name = "price")]
        public decimal Price { get; set; }
    }

    [DataContract]
    public class CreateSupportTicketRequest
    {
        [DataMember(Name = "subject")]
        public string Subject { get; set; } = string.Empty;

        [DataMember(Name = "message")]
        public string Message { get; set; } = string.Empty;
    }

    [DataContract]
    public class RoleUpdateRequest
    {
        [DataMember(Name = "role")]
        public string Role { get; set; } = string.Empty;
    }
}
