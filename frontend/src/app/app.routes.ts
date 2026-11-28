import { Routes } from '@angular/router';
import { authGuard } from './core/auth.guard';

// Cada tela é carregada sob demanda (lazy loading): o pacote inicial fica menor.
export const routes: Routes = [
  {
    path: 'login',
    title: 'Entrar',
    loadComponent: () => import('./pages/login/login').then((m) => m.LoginPage),
  },
  {
    path: '',
    canActivate: [authGuard],
    children: [
      {
        path: '',
        title: 'Início',
        loadComponent: () => import('./pages/home/home').then((m) => m.HomePage),
      },
      {
        path: 'produtos',
        title: 'Produtos',
        loadComponent: () => import('./pages/produtos/produtos').then((m) => m.ProdutosPage),
      },
      {
        path: 'pedido',
        title: 'Pedido',
        loadComponent: () => import('./pages/pedido/pedido').then((m) => m.PedidoPage),
      },
      {
        path: 'pedido/:id',
        title: 'Pedido',
        loadComponent: () => import('./pages/pedido/pedido').then((m) => m.PedidoPage),
      },
      {
        path: 'notas',
        title: 'Notas fiscais',
        loadComponent: () => import('./pages/notas/notas').then((m) => m.NotasPage),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
