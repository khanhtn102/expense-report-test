export interface AuthenticationDto {
  access_token: string | null;
  refresh_token: string | null;
  id_token: string | null;
  expires_in: number;
  token_type: string | null;
  session_id: string | null;
}

export interface IdentityDto {
  authorizeUri: string;
  tokenUri: string;
  metadataUri: string;
}

export interface SignInRequest {
  code: string;
}

export interface CredentialSignInRequest {
  email: string;
  password: string;
}

export interface RegisterCredentialRequest {
  email: string;
  password: string;
}

export interface RefreshTokenRequest {
  refreshToken: string;
  sessionId: string;
}

export interface LogoutRequest {
  sessionId: string;
}
