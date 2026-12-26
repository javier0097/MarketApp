import { Container, Title } from "@mantine/core";
import InboundEdit from "./inventory/InboundEdit.tsx";
import InboundForm from "./inventory/InboundForm.tsx";
import MovementList from "./inventory/MovementList.tsx";
import SplitForm from "./inventory/SplitForm.tsx";
import ProductEdit from "./products/ProductEdit.tsx";
import ProductForm from "./products/ProductForm.tsx";
import ProductList from "./products/ProductList.tsx";
import SaleForm from "./sales/SaleForm.tsx";
import SaleList from "./sales/SaleList.tsx";

function App() {
  const editPath = window.location.pathname.match(
    /^\/productos\/(\d+)\/editar$/,
  );
  if (editPath) {
    return (
      <Container component="main" size="xs" py="xl">
        <title>Editar producto - MarketApp</title>
        <Title order={1} mb="lg">
          Editar producto
        </Title>
        <ProductEdit productId={Number(editPath[1])} />
      </Container>
    );
  }

  const inboundEditPath = window.location.pathname.match(
    /^\/inventario\/movimientos\/(\d+)\/editar$/,
  );
  if (inboundEditPath) {
    return (
      <Container component="main" size="xs" py="xl">
        <title>Editar ingreso - MarketApp</title>
        <Title order={1} mb="lg">
          Editar ingreso
        </Title>
        <InboundEdit movementId={Number(inboundEditPath[1])} />
      </Container>
    );
  }

  if (window.location.pathname === "/inventario/ingresar") {
    return (
      <Container component="main" size="xs" py="xl">
        <title>Ingresar mercadería - MarketApp</title>
        <Title order={1} mb="lg">
          Ingresar mercadería
        </Title>
        <InboundForm />
      </Container>
    );
  }

  if (window.location.pathname === "/inventario/fraccionar") {
    return (
      <Container component="main" size="xs" py="xl">
        <title>Fraccionar paquete - MarketApp</title>
        <Title order={1} mb="lg">
          Fraccionar paquete
        </Title>
        <SplitForm />
      </Container>
    );
  }

  if (window.location.pathname === "/inventario/movimientos") {
    return (
      <Container component="main" size="xl" py="xl">
        <title>Ver movimientos - MarketApp</title>
        <Title order={1} mb="lg">
          Ver movimientos
        </Title>
        <MovementList />
      </Container>
    );
  }

  if (window.location.pathname === "/ventas/registrar") {
    return (
      <Container component="main" size="md" py="xl">
        <title>Registrar venta - MarketApp</title>
        <Title order={1} mb="lg">
          Registrar venta
        </Title>
        <SaleForm />
      </Container>
    );
  }

  if (window.location.pathname === "/ventas") {
    return (
      <Container component="main" size="lg" py="xl">
        <title>Ver ventas - MarketApp</title>
        <Title order={1} mb="lg">
          Ver ventas
        </Title>
        <SaleList />
      </Container>
    );
  }

  if (window.location.pathname === "/productos") {
    return (
      <Container component="main" size="lg" py="xl">
        <title>Ver productos - MarketApp</title>
        <Title order={1} mb="lg">
          Ver productos
        </Title>
        <ProductList />
      </Container>
    );
  }

  return (
    <Container component="main" size="xs" py="xl">
      <title>Registrar producto - MarketApp</title>
      <Title order={1} mb="lg">
        Registrar producto
      </Title>
      <ProductForm />
    </Container>
  );
}

export default App;
