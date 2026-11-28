import { Routes } from '@angular/router';
import { Home } from './components/home/home';
import { ProdutosComponent } from './components/produtos/produtos';
import { PedidoCriarComponent } from './components/pedido-criar/pedido-criar';
import { NotasComponent } from './components/notas/notas';

export const routes: Routes = [
  { path: '', component: Home },
  { path: 'produtos', component: ProdutosComponent },
  { path: 'pedidos/criar', component: PedidoCriarComponent },
  { path: 'notas', component: NotasComponent}
];
