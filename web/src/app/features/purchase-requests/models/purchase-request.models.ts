export type PurchaseRequestStatus = 'Draft' | 'Submitted' | 'Approved' | 'Rejected';

export interface PurchaseRequestListItem {
  id: number;
  requestNo: string;
  departmentName: string;
  requestedBy: string;
  status: PurchaseRequestStatus;
  lineCount: number;
  totalAmount: number;
  createdAt: string;
}

export interface PurchaseRequestLine {
  id: number;
  itemId: number;
  itemCode: string;
  itemName: string;
  unit: string;
  quantity: number;
  unitPrice: number;
  lineTotal: number;
}

export interface PurchaseRequestDetails {
  id: number;
  requestNo: string;
  departmentId: number;
  departmentName: string;
  requestedBy: string;
  status: PurchaseRequestStatus;
  totalAmount: number;
  note: string | null;
  createdAt: string;
  lines: PurchaseRequestLine[];
}

export interface PurchaseRequestLineInput {
  itemId: number;
  quantity: number;
  unitPrice: number;
}

export interface CreatePurchaseRequestRequest {
  departmentId: number;
  requestedBy: string;
  note?: string | null;
  lines: PurchaseRequestLineInput[];
}

export interface UpdatePurchaseRequestRequest {
  departmentId: number;
  requestedBy: string;
  note?: string | null;
  lines: PurchaseRequestLineInput[];
}

export interface RejectPurchaseRequestRequest {
  note: string;
}

export interface PurchaseRequestQueryParams {
  search?: string;
  status?: PurchaseRequestStatus | '';
  departmentId?: number | null;
  page?: number;
  size?: number;
}
