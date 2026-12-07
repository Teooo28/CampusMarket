# Campus Market — Entity-Relationship (ER) Diagram

This document describes the relational database schema for **Campus Market** (ASP.NET Core MVC + Entity Framework Core + SQL Server).

```mermaid
erDiagram
    ApplicationUser {
        string Id PK "From IdentityUser"
        string Email
        string UserName "Equals Email, used for login"
        string PhoneNumber "From IdentityUser"
        string DisplayName UK "Username chosen by the user, Nullable until profile is completed"
        string FirstName
        string LastName
        string FullName "FirstName + LastName"
        datetime CreatedAt
    }

    Category {
        int Id PK
        string Name UK "Unique, Required"
    }

    Listing {
        int Id PK
        string Title
        string Description
        string ImagePath
        decimal Price "Range > 0"
        int Stock "Range >= 0"
        int Condition "Enum: New, LikeNew, Used"
        int Status "Enum: Pending, Approved, Rejected"
        string AdminFeedback "Nullable"
        double AverageRating "Auto-calculated"
        datetime CreatedAt
        int CategoryId FK
        string SellerId FK
    }

    Review {
        int Id PK
        int Rating "Nullable (1-5)"
        string Comment "Nullable"
        datetime CreatedAt
        int ListingId FK "Unique with UserId"
        string UserId FK "Unique with ListingId"
    }

    CartItem {
        int Id PK
        int Quantity "Range 1-100"
        string UserId FK "Unique with ListingId"
        int ListingId FK "Unique with UserId"
    }

    Reservation {
        int Id PK
        int Quantity
        decimal TotalPrice
        datetime ReservedAt
        int Status "Enum: Pending, Confirmed, Cancelled"
        string UserId FK
        int ListingId FK
    }

    Favorite {
        int Id PK
        datetime AddedAt
        string UserId FK "Unique with ListingId"
        int ListingId FK "Unique with UserId"
    }

    Notification {
        int Id PK
        string Message "Max 300"
        string LinkUrl "Nullable, max 200"
        bool IsRead
        datetime CreatedAt
        string UserId FK
    }

    SellerRequest {
        int Id PK
        int Status "Enum: Pending, Approved, Rejected"
        string Reason "Nullable"
        datetime CreatedAt
        datetime ReviewedAt "Nullable"
        string UserId FK
    }

    Faq {
        int Id PK
        string Question
        string Answer
        int ListingId FK
    }

    Category ||--o{ Listing : "has (Cascade Delete)"
    ApplicationUser ||--o{ Listing : "sells (Restrict)"
    ApplicationUser ||--o{ Review : "writes (Restrict)"
    ApplicationUser ||--o{ CartItem : "has in cart (Restrict)"
    ApplicationUser ||--o{ Reservation : "places (Restrict)"
    ApplicationUser ||--o{ Favorite : "saves (Restrict)"
    ApplicationUser ||--o{ SellerRequest : "submits (Cascade)"
    ApplicationUser ||--o{ Notification : "receives (Restrict)"
    Listing ||--o{ Review : "receives (Cascade)"
    Listing ||--o{ CartItem : "in cart (Cascade)"
    Listing ||--o{ Reservation : "reserved in (Cascade)"
    Listing ||--o{ Favorite : "favorited in (Cascade)"
    Listing ||--o{ Faq : "has (Cascade)"