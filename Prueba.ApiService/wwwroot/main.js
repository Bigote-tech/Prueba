document.addEventListener("DOMContentLoaded", () => {
    const inputsNumericos = document.querySelectorAll('input[type="number"]');

    inputsNumericos.forEach(input => {
        if (!input.hasAttribute("min")) {
            input.setAttribute("min", "0");
        }

        input.addEventListener("keydown", function (e) {
            if (e.key === "-" || e.key === "+" || e.key === "e" || e.key === "E") {
                e.preventDefault();
            }
        });

        input.addEventListener("paste", function (e) {
            const textoPegado = e.clipboardData.getData("text");

            if (textoPegado.includes("-") || textoPegado.includes("+") || textoPegado.includes("e") || textoPegado.includes("E")) {
                e.preventDefault();
            }
        });

        input.addEventListener("input", function () {
            if (this.value === "") return;

            const minimo = Number(this.min || 0);

            if (Number(this.value) < minimo) {
                this.value = minimo;
            }
        });
    });
});

function getBaseUrl() {
    return document.getElementById("baseUrl").value.trim();
}

function getToken() {
    return document.getElementById("token").value.trim();
}

function mostrar(data) {
    document.getElementById("resultado").textContent =
        typeof data === "string" ? data : JSON.stringify(data, null, 2);
}

async function request(endpoint, method = "GET", body = null) {
    const headers = {
        "Content-Type": "application/json"
    };

    const token = getToken();

    if (token) {
        headers["Authorization"] = "Bearer " + token;
    }

    const options = {
        method: method,
        headers: headers
    };

    if (body !== null) {
        options.body = JSON.stringify(body);
    }

    try {
        const response = await fetch(getBaseUrl() + endpoint, options);

        let data;
        const contentType = response.headers.get("content-type");

        if (contentType && contentType.includes("application/json")) {
            data = await response.json();
        } else {
            data = await response.text();
        }

        mostrar({
            status: response.status,
            ok: response.ok,
            respuesta: data
        });

        return data;

    } catch (error) {
        mostrar("Error al conectar con la API: " + error.message);
    }
}

/* PRUEBA DE CONEXION */

async function probarConexion() {
    await request("/api/categories");
}

/* AUTENTICACION */

async function login() {
    const body = {
        nombreUsuario: document.getElementById("loginUsuario").value,
        contrasena: document.getElementById("loginContrasena").value
    };

    const data = await request("/api/auth/login", "POST", body);

    if (data && data.token) {
        document.getElementById("token").value = data.token;
    }
}

/* CATEGORIAS */

async function crearCategoria() {
    const body = {
        nombre: document.getElementById("catNombre").value,
        estado: document.getElementById("catEstado").value
    };

    await request("/api/categories", "POST", body);
}

async function listarCategorias() {
    await request("/api/categories");
}

async function obtenerCategoria() {
    const id = document.getElementById("catId").value;

    await request("/api/categories/" + id);
}

async function actualizarCategoria() {
    const id = document.getElementById("catId").value;

    const body = {
        nombre: document.getElementById("catNombreUpdate").value,
        estado: document.getElementById("catEstadoUpdate").value
    };

    await request("/api/categories/" + id, "PUT", body);
}

async function eliminarCategoria() {
    const id = document.getElementById("catId").value;

    await request("/api/categories/" + id, "DELETE");
}

/* PRODUCTOS */

async function crearProducto() {
    const body = {
        codigo: document.getElementById("prodCodigo").value,
        nombre: document.getElementById("prodNombre").value,
        idCategoria: Math.max(1, Number(document.getElementById("prodCategoria").value)),
        precio: Math.max(0, Number(document.getElementById("prodPrecio").value)),
        estado: document.getElementById("prodEstado").value
    };

    await request("/api/products", "POST", body);
}

async function listarProductos() {
    const search = document.getElementById("search").value;
    const categoryId = document.getElementById("filterCategoria").value;
    const estado = document.getElementById("filterEstado").value;
    const page = document.getElementById("page").value || 1;
    const pageSize = document.getElementById("pageSize").value || 10;
    const sortBy = document.getElementById("sortBy").value;
    const sortDir = document.getElementById("sortDir").value;

    let url = `/api/products?page=${page}&pageSize=${pageSize}&sortBy=${sortBy}&sortDir=${sortDir}`;

    if (search) {
        url += `&search=${encodeURIComponent(search)}`;
    }

    if (categoryId) {
        url += `&categoryId=${categoryId}`;
    }

    if (estado) {
        url += `&estado=${encodeURIComponent(estado)}`;
    }

    await request(url);
}

async function obtenerProducto() {
    const id = document.getElementById("prodId").value;

    await request("/api/products/" + id);
}

async function actualizarProducto() {
    const id = document.getElementById("prodId").value;

    const body = {
        nombre: document.getElementById("prodNombreUpdate").value,
        idCategoria: Number(document.getElementById("prodCategoriaUpdate").value),
        precio: Number(document.getElementById("prodPrecioUpdate").value),
        estado: document.getElementById("prodEstadoUpdate").value
    };

    await request("/api/products/" + id, "PUT", body);
}

async function eliminarProducto() {
    const id = document.getElementById("prodId").value;

    await request("/api/products/" + id, "DELETE");
}

async function activarProducto() {
    const id = document.getElementById("prodEstadoId").value;

    await request("/api/products/" + id + "/activate", "PUT");
}

async function desactivarProducto() {
    const id = document.getElementById("prodEstadoId").value;

    await request("/api/products/" + id + "/deactivate", "PUT");
}

/* INVENTARIO */

async function registrarMovimiento() {
    const body = {
        idProducto: Math.max(1, Number(document.getElementById("movProducto").value)),
        tipo: document.getElementById("movTipo").value,
        cantidad: Math.max(1, Number(document.getElementById("movCantidad").value)),
        referencia: document.getElementById("movReferencia").value
    };

    await request("/api/inventory/movements", "POST", body);
}

async function verKardex() {
    const id = document.getElementById("kardexProducto").value;

    await request("/api/inventory/kardex/" + id);
}

async function verStock() {
    const categoryId = document.getElementById("stockCategoria").value;
    const threshold = document.getElementById("stockThreshold").value;
    const belowThresholdOnly = document.getElementById("belowThresholdOnly").checked;

    let url = `/api/inventory/stock?belowThresholdOnly=${belowThresholdOnly}`;

    if (categoryId) {
        url += `&categoryId=${categoryId}`;
    }

    if (threshold) {
        url += `&threshold=${threshold}`;
    }

    await request(url);
}