import { HttpBackend, HttpErrorResponse, HttpRequest, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { defer, of } from 'rxjs';
import { API_URL } from '../config/api-url';
import type { CreateOrderRequest, OrderTicket } from '../features/orders/models/order.model';
import type {
  CreateReservationRequest,
  DashboardData,
  Reservation,
} from '../services/dashboard-service/dashboard-service';
import { Menuservice } from '../services/menu-service/menu-service';
import { DemoSession } from './demo-session';

function reject(message: string): never {
  throw new HttpErrorResponse({ status: 400, error: { message } });
}

// No network fallback. Closing the tab or refreshing discards every change.
@Injectable()
export class DemoBackend implements HttpBackend {
  private readonly session = inject(DemoSession);
  private readonly menu = Object.values(inject(Menuservice).Menu).flatMap((group) => group.items);
  private readonly reservations: Reservation[] = [
    { name: 'Maya Ali', time: '6:30 PM', table: 'Terrace', guests: 4 },
    { name: 'Zaid Omar', time: '8:00 PM', table: 'Indoor', guests: 2 },
  ];
  private readonly orders: OrderTicket[] = [];

  constructor() {
    this.addOrder({
      table: 'Table 3',
      dishes: [
        { name: 'Falafel', quantity: 3 },
        { name: 'Hummus', quantity: 2 },
      ],
    }).orderstatus = 'Served';
    this.addOrder({
      table: 'Terrace',
      dishes: [
        { name: 'Mansaf', quantity: 4 },
        { name: 'Mint Lemonade', quantity: 4 },
      ],
    }).orderstatus = 'In The Kitchen';
    this.addOrder({
      table: 'Table 2',
      dishes: [
        { name: 'Chicken Shawarma', quantity: 2 },
        { name: 'Knafeh', quantity: 1 },
      ],
    });
  }

  handle(request: HttpRequest<unknown>) {
    return defer(() => of(new HttpResponse({ body: structuredClone(this.respond(request)) })));
  }

  private respond(request: HttpRequest<unknown>) {
    const endpoint = API_URL + '/Dashboard';
    if (request.method === 'POST' && request.url === endpoint + '/reservations') {
      const input = request.body as CreateReservationRequest;
      const reservation = {
        name: input.name,
        time: input.time,
        table: input.seating,
        guests: input.guests,
      };
      const today = new Date();
      if (
        input.date ===
        new Date(today.getTime() - today.getTimezoneOffset() * 60000).toISOString().slice(0, 10)
      ) {
        this.reservations.push(reservation);
      }
      return reservation;
    }
    if (!this.session.isAdmin()) reject('Choose the kitchen preview to manage orders.');
    if (request.method === 'GET' && request.url === endpoint) return this.summary();
    if (request.method === 'POST' && request.url === endpoint + '/orders')
      return this.addOrder(request.body as CreateOrderRequest);
    if (request.method === 'PUT' && request.url.startsWith(endpoint + '/orders/')) {
      const match = request.url.slice(endpoint.length).match(/^\/orders\/(\d+)\/(advance|cancel)$/);
      if (match) return this.changeStatus(Number(match[1]), match[2] === 'cancel');
    }
    return reject('Unavailable in demo mode.');
  }

  private addOrder(input: CreateOrderRequest) {
    if (!input.table.trim() || !input.dishes.length) reject('Select a table and a dish.');
    const dishes = input.dishes.map((item) => {
      const dish = this.menu.find((d) => d.name.toLowerCase() === item.name.toLowerCase());
      if (!dish || item.quantity < 1) reject('Choose a valid dish and quantity.');
      return { name: item.name, quantity: item.quantity, unitPrice: dish.price };
    });
    const id = this.orders.length + 1;
    const ticket: OrderTicket = {
      id,
      ordernum: '#' + (2480 + id),
      table: input.table,
      dishes,
      orderstatus: 'Received',
      readytime: '20 mins',
      total: dishes.reduce((sum, d) => sum + Math.round(d.unitPrice * 100) * d.quantity, 0) / 100,
      createdAt: new Date().toISOString(),
      readyAt: new Date(Date.now() + 1200000).toISOString(),
    };
    this.orders.unshift(ticket);
    return ticket;
  }

  private changeStatus(id: number, cancel: boolean) {
    const order = this.orders.find((ticket) => ticket.id === id);
    if (!order || order.orderstatus === 'Cancelled' || (cancel && order.orderstatus === 'Served'))
      reject('Order is no longer active.');
    const states = ['Received', 'In The Kitchen', 'Served'];
    order.orderstatus = cancel
      ? 'Cancelled'
      : states[(states.indexOf(order.orderstatus) + 1) % states.length];
    return order;
  }

  private summary(): DashboardData {
    const active = this.orders.filter((order) => order.orderstatus !== 'Cancelled');
    const total = active.reduce((sum, order) => sum + (order.total ?? 0), 0);
    const counts = new Map<string, number>();
    for (const dish of active.flatMap((order) => order.dishes)) {
      counts.set(dish.name, (counts.get(dish.name) ?? 0) + dish.quantity);
    }
    return {
      ordertickets: this.orders,
      tonightreservations: this.reservations,
      mostordered: Array.from(counts, ([name, quantity]) => ({ name, quantity }))
        .sort((a, b) => b.quantity - a.quantity)
        .slice(0, 5),
      restaurantinfo: [
        {
          title: 'Orders today',
          value: String(this.orders.length),
          describe: 'Orders on the board',
          color: 'up',
        },
        {
          title: 'Reservations',
          value: String(this.reservations.length),
          describe: 'Booked for tonight',
          color: '',
        },
        { title: 'Sales', value: '$' + total.toFixed(2), describe: 'Demo sales', color: 'up' },
        {
          title: 'Guest rating',
          value: '4.5',
          describe: 'Average rating from customers',
          color: '',
        },
      ],
    };
  }
}
