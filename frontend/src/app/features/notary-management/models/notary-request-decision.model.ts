// ==========================================
// ACTIONS DU NOTAIRE
// ==========================================

export type NotaryRequestDecisionAction = 'accept' | 'refuse';

// ==========================================
// CONFIRMATION SÉLECTIONNÉE
// ==========================================

export interface NotaryRequestDecision {
  requestId: string | null;

  action: NotaryRequestDecisionAction;
}

// ==========================================
// COMMANDE DESTINÉE AU FUTUR SERVICE
// ==========================================

export interface NotaryRequestDecisionCommand {
  operationId: number;

  requestId: string;

  action: NotaryRequestDecisionAction;
}

// ==========================================
// ÉTAT DU TRAITEMENT
// ==========================================

export type NotaryRequestDecisionState =
  | {
      status: 'idle';
    }
  | {
      status: 'submitting';

      operationId: number;
    }
  | {
      status: 'error';

      operationId: number;

      errorKey: string;
    }
  | {
      status: 'succeeded';

      operationId: number;
    };
