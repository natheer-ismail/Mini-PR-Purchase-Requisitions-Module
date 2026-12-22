export interface ProblemDetails {
  type?: string;
  title?: string;
  status?: number;
  detail?: string;
  instance?: string;
}

export interface ValidationProblemDetails extends ProblemDetails {
  errors?: Record<string, string[]>;
}

export interface ApiErrorState {
  status: number;
  title: string;
  message: string;
  fieldErrors: Record<string, string[]>;
}
