import { HttpClient, provideHttpClient, withInterceptors } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { credentialsInterceptor } from './credentials-interceptor';

describe('credentialsInterceptor', () => {
  let http: HttpClient;
  let backend: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        provideHttpClient(withInterceptors([credentialsInterceptor])),
        provideHttpClientTesting(),
      ],
    });
    http = TestBed.inject(HttpClient);
    backend = TestBed.inject(HttpTestingController);
  });

  afterEach(() => backend.verify());

  it('sends credentials with API requests', () => {
    http.get('/api/auth/me').subscribe();

    expect(backend.expectOne('/api/auth/me').request.withCredentials).toBe(true);
  });

  it('leaves other requests untouched', () => {
    http.get('/icons.svg').subscribe();
    http.get('/apiary/data.json').subscribe();

    expect(backend.expectOne('/icons.svg').request.withCredentials).toBe(false);
    expect(backend.expectOne('/apiary/data.json').request.withCredentials).toBe(false);
  });
});
