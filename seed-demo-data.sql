-- Demo data for ECommerceDb. Safe to run more than once: existing rows are not duplicated,
-- and the stock of the demo products is reset.
-- Demo login: saga.demo@example.com / Passw0rd!
SET NOCOUNT ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;

-- Roles
INSERT INTO Roles (RoleName, IsActive, CreatedBy)
SELECT v.RoleName, 1, 'seed'
FROM (VALUES (N'Admin'), (N'Customer')) v(RoleName)
WHERE NOT EXISTS (SELECT 1 FROM Roles r WHERE r.RoleName = v.RoleName);

-- Users (the password column holds a BCrypt hash)
INSERT INTO Users (FirstName, LastName, Email, [Password], IsActive, CreatedBy)
SELECT v.FirstName, v.LastName, v.Email, N'$2a$11$LSU3rMUv5xDmFSWRQv125OATo.yfGqffd4dMjHqWvpnLiMih0V82S', 1, 'seed'
FROM (VALUES
    (N'Saga',  N'Demo',   N'saga.demo@example.com'),
    (N'Asha',  N'Sample', N'asha.sample@example.com'),
    (N'Vikram', N'Test',  N'vikram.test@example.com')
) v(FirstName, LastName, Email)
WHERE NOT EXISTS (SELECT 1 FROM Users u WHERE u.Email = v.Email);

INSERT INTO UserRoles (UserId, RoleId, CreatedBy)
SELECT u.Id, r.Id, 'seed'
FROM Users u
JOIN Roles r ON r.RoleName = CASE WHEN u.Email = N'saga.demo@example.com' THEN N'Admin' ELSE N'Customer' END
WHERE u.Email IN (N'saga.demo@example.com', N'asha.sample@example.com', N'vikram.test@example.com')
  AND NOT EXISTS (SELECT 1 FROM UserRoles x WHERE x.UserId = u.Id AND x.RoleId = r.Id);

-- Categories
INSERT INTO Categories (Name, [Description], CreatedBy)
SELECT v.Name, v.[Description], 'seed'
FROM (VALUES
    (N'Footwear',    N'Shoes and sandals'),
    (N'Electronics', N'Gadgets and accessories'),
    (N'Books',       N'Technical books')
) v(Name, [Description])
WHERE NOT EXISTS (SELECT 1 FROM Categories c WHERE c.Name = v.Name);

-- Products
DECLARE @products TABLE (Name nvarchar(200), [Description] nvarchar(2000), Price decimal(18,2), Stock int, Category nvarchar(200));
INSERT INTO @products VALUES
    (N'Saga Shoes',          N'Main demo product',          100.00, 10, N'Footwear'),
    (N'Trail Sandals',       N'Outdoor sandals',             45.00, 25, N'Footwear'),
    (N'Wireless Mouse',      N'Bluetooth mouse',             20.00, 50, N'Electronics'),
    (N'Limited Headphones',  N'Only one left, for the not-enough-stock demo', 150.00, 1, N'Electronics'),
    (N'Distributed Systems', N'Book on distributed systems', 60.00, 15, N'Books');

INSERT INTO Products (Name, [Description], Price, StockQuantity, CategoryId, IsActive, CreatedBy)
SELECT p.Name, p.[Description], p.Price, p.Stock,
       (SELECT MIN(c.Id) FROM Categories c WHERE c.Name = p.Category), 1, 'seed'
FROM @products p
WHERE NOT EXISTS (SELECT 1 FROM Products x WHERE x.Name = p.Name);

UPDATE x SET x.StockQuantity = p.Stock
FROM Products x JOIN @products p ON p.Name = x.Name;

-- Two past orders, so the order tables are not empty
INSERT INTO Orders (OrderNumber, TotalAmount, [Status], UserId, CreatedBy)
SELECT v.OrderNumber, v.Total, v.[Status], (SELECT MIN(Id) FROM Users WHERE Email = v.Email), 'seed'
FROM (VALUES
    (N'ORD-SEED-001', 90.00, N'Confirmed', N'asha.sample@example.com'),
    (N'ORD-SEED-002', 60.00, N'Cancelled', N'vikram.test@example.com')
) v(OrderNumber, Total, [Status], Email)
WHERE NOT EXISTS (SELECT 1 FROM Orders o WHERE o.OrderNumber = v.OrderNumber);

INSERT INTO OrderItems (OrderId, ProductId, ProductName, Quantity, UnitPrice, TotalPrice, CreatedBy)
SELECT o.Id, p.Id, p.Name, v.Quantity, p.Price, p.Price * v.Quantity, 'seed'
FROM (VALUES
    (N'ORD-SEED-001', N'Trail Sandals', 2),
    (N'ORD-SEED-002', N'Distributed Systems', 1)
) v(OrderNumber, ProductName, Quantity)
JOIN Orders o ON o.OrderNumber = v.OrderNumber
JOIN Products p ON p.Id = (SELECT MIN(Id) FROM Products WHERE Name = v.ProductName)
WHERE NOT EXISTS (SELECT 1 FROM OrderItems i WHERE i.OrderId = o.Id);

COMMIT TRANSACTION;

-- Ids to use in the demo requests
SELECT Id AS ProductId, Name, Price, StockQuantity FROM Products ORDER BY Id;
