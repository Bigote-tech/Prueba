USE Prueba;
GO

/*TABLA CATEGORIA*/
CREATE TABLE Category (
    Id INT IDENTITY(1,1) NOT NULL,
    Nombre VARCHAR(50) NOT NULL,
    Estado VARCHAR(30) NOT NULL,

    CONSTRAINT PK_Category PRIMARY KEY (Id)
);
GO

/*TABLA PRODUCTOS*/
CREATE TABLE Product (
    Id INT IDENTITY(1,1) NOT NULL,
    Codigo VARCHAR(30) NOT NULL,
    Nombre VARCHAR(50) NOT NULL,
    Id_Categoria INT NOT NULL,
    Precio DECIMAL(10,2) NOT NULL,
    Estado VARCHAR(30) NOT NULL,
    Fecha_Creacion DATETIME NOT NULL DEFAULT GETDATE(),

    CONSTRAINT PK_Product PRIMARY KEY (Id),
    CONSTRAINT UQ_Product_Codigo UNIQUE (Codigo),
    CONSTRAINT FK_Product_Category FOREIGN KEY (Id_Categoria)
        REFERENCES Category(Id)
);
GO

/*TABLA INVENTARIO*/
CREATE TABLE MovInv (
    Id INT IDENTITY(1,1) NOT NULL,
    Id_Producto INT NOT NULL,
    Tipo VARCHAR(20) NOT NULL,
    Cantidad INT NOT NULL,
    Fecha DATETIME NOT NULL DEFAULT GETDATE(),
    Referencia VARCHAR(100) NULL,

    CONSTRAINT PK_MovInv PRIMARY KEY (Id),
    CONSTRAINT FK_MovInv_Product FOREIGN KEY (Id_Producto)
        REFERENCES Product(Id),
    CONSTRAINT CK_MovInv_Tipo CHECK (Tipo IN ('Entrada', 'Salida')),
    CONSTRAINT CK_MovInv_Cantidad CHECK (Cantidad > 0)
);
GO


/*TABLA USUARIO*/
CREATE TABLE [User] (
    Id INT IDENTITY(1,1) NOT NULL,
    NombreUsuario VARCHAR(50) NOT NULL,
    Contrasena VARCHAR(100) NOT NULL,
    Nombre VARCHAR(100) NOT NULL,
    Correo VARCHAR(100) NOT NULL,
    Estado VARCHAR(30) NOT NULL,

    CONSTRAINT PK_User PRIMARY KEY (Id),
    CONSTRAINT UQ_User_NombreUsuario UNIQUE (NombreUsuario)
);
GO

/*INGRESAR 3 CATEGORIAS*/

INSERT INTO Category(Nombre, Estado)
VALUES
('Bebidas', 'Activo'),
('Alimentos', 'Activo'),
('Limpieza', 'Activo');
GO

/*INGRESAR 10 PRODUCTOS*/

INSERT INTO Product (Codigo, Nombre, Id_Categoria, Precio, Estado)
VALUES
('PROD001', 'Coca Cola 2L', 1, 45.00, 'Activo'),
('PROD002', 'Pepsi 2L', 1, 43.00, 'Activo'),
('PROD003', 'Agua Purificada 1L', 1, 20.00, 'Activo'),
('PROD004', 'Arroz 1kg', 2, 38.50, 'Activo'),
('PROD005', 'Frijoles 1kg', 2, 42.00, 'Activo'),
('PROD006', 'Azucar 1kg', 2, 35.00, 'Activo'),
('PROD007', 'Aceite 1L', 2, 95.00, 'Activo'),
('PROD008', 'Jabon Liquido', 3, 75.00, 'Activo'),
('PROD009', 'Cloro 1L', 3, 30.00, 'Activo'),
('PROD010', 'Detergente 500g', 3, 60.00, 'Activo');
GO


/*USUARIOS DE PRUEBA*/

INSERT INTO [User] (NombreUsuario, Contrasena, Nombre, Correo, Estado)
VALUES
('admin', '12345', 'Administrador', 'admin@gmail.com', 'Activo'),
('josue', '12345', 'Josue Salinas', 'josue@gmail.com', 'Activo');
GO

/* 15 MOVIMIENTOS DE INVENTARIO*/

INSERT INTO MovInv (Id_Producto, Tipo, Cantidad, Referencia)
VALUES
(1, 'Entrada', 50, 'Compra inicial'),
(2, 'Entrada', 40, 'Compra inicial'),
(3, 'Entrada', 60, 'Compra inicial'),
(4, 'Entrada', 100, 'Compra inicial'),
(5, 'Entrada', 80, 'Compra inicial'),
(6, 'Entrada', 70, 'Compra inicial'),
(7, 'Entrada', 30, 'Compra inicial'),
(8, 'Entrada', 25, 'Compra inicial'),
(9, 'Entrada', 45, 'Compra inicial'),
(10, 'Entrada', 35, 'Compra inicial'),
(1, 'Salida', 5, 'Venta'),
(4, 'Salida', 10, 'Venta'),
(5, 'Salida', 8, 'Venta'),
(8, 'Salida', 3, 'Venta'),
(10, 'Salida', 6, 'Venta');
GO

/*CONSULTAS*/

SELECT * 
FROM Category;

SELECT * 
FROM Product;

SELECT * 
FROM MovInv;

SELECT *
FROM [User];
GO