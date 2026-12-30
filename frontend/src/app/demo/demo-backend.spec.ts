import { HttpBackend, HttpClient } from '@angular/common/http';
import { TestBed } from '@angular/core/testing';
import { firstValueFrom } from 'rxjs';
import { API_URL } from '../config/api-url';
import { DashboardService } from '../services/dashboard-service/dashboard-service';
import { DemoBackend } from './demo-backend';
import { DemoSession } from './demo-session';

describe('Restaurant preview', () => {
  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [DemoSession, { provide: HttpBackend, useClass: DemoBackend }],
    });
  });

  it('uses menu prices and removes cancelled orders from sales', async () => {
    const service = TestBed.inject(DashboardService);
    const sales = async () =>
      (await firstValueFrom(service.getDashboard())).restaurantinfo[2].value;
    const before = await sales();
    const ticket = await firstValueFrom(
      service.createOrder({ table: 'Table 4', dishes: [{ name: 'Hummus', quantity: 2 }] }),
    );
    expect(ticket.total).toBe(3.98);
    expect(await sales()).not.toBe(before);
    await firstValueFrom(service.cancelOrder(ticket.id));
    expect(await sales()).toBe(before);
  });

  it('blocks kitchen access in guest mode', async () => {
    TestBed.inject(DemoSession).isAdmin.set(false);
    await expect(
      firstValueFrom(TestBed.inject(DashboardService).getDashboard()),
    ).rejects.toMatchObject({ status: 400 });
  });

  it('keeps customer messages and sign-in requests offline', async () => {
    for (const path of ['/contact', '/Auth/login']) {
      await expect(
        firstValueFrom(TestBed.inject(HttpClient).post(API_URL + path, {})),
      ).rejects.toMatchObject({ status: 400 });
    }
  });
});
