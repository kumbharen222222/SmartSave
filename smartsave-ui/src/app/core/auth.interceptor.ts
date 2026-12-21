import { HttpInterceptorFn } from '@angular/common/http';

export const authInterceptor: HttpInterceptorFn = (request, next) => {
  const session = localStorage.getItem('smartsave.session');
  if (!session) return next(request);

  try {
    const token = (JSON.parse(session) as { token?: string }).token;
    return next(token
      ? request.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
      : request);
  } catch {
    localStorage.removeItem('smartsave.session');
    return next(request);
  }
};
