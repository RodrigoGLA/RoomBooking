export interface LoginRequest {
  userName: string;
  password: string;
}

export interface AuthResult {
  token: string;
  expiresAtUtc: string;
  userId: string;
  userName: string;
}
