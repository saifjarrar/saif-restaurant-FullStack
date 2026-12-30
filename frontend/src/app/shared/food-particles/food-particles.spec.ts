import { ComponentFixture, TestBed } from '@angular/core/testing';
import { FoodParticlesComponent } from './food-particles';

describe('FoodParticlesComponent', () => {
  let component: FoodParticlesComponent;
  let fixture: ComponentFixture<FoodParticlesComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FoodParticlesComponent],
    }).compileComponents();

    fixture = TestBed.createComponent(FoodParticlesComponent);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
