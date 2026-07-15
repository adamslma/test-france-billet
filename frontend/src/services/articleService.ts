import { apiClient } from '../api/apiClient'
import type {
  ArticleResponse,
  ArticleSearchCriteria,
  BulkOperationRequest,
  CreateArticleRequest,
  InventoryRequest,
  ProvisionStockRequest,
  SaleStockRequest,
  StockMovement,
  UpdateBatchDlcRequest,
  UpdateArticleRequest,
} from '../types/article'

const ARTICLES_PATH = '/articles'

export function getArticles(): Promise<ArticleResponse[]> {
  return apiClient<ArticleResponse[]>(ARTICLES_PATH)
}

export function createArticle(
  article: CreateArticleRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(ARTICLES_PATH, {
    method: 'POST',
    body: JSON.stringify(article),
  })
}

export function searchArticles(
  criteria: ArticleSearchCriteria,
): Promise<ArticleResponse[]> {
  const query = new URLSearchParams()

  if (criteria.name?.trim()) {
    query.set('name', criteria.name.trim())
  }

  if (criteria.ean?.trim()) {
    query.set('ean', criteria.ean.trim())
  }

  if (criteria.articleType) {
    query.set('articleType', criteria.articleType)
  }

  return apiClient<ArticleResponse[]>(`${ARTICLES_PATH}/search?${query}`)
}

export function updateArticle(
  ean13: string,
  article: UpdateArticleRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}`,
    {
      method: 'PUT',
      body: JSON.stringify(article),
    },
  )
}

export function deleteArticle(ean13: string): Promise<void> {
  return apiClient<void>(`${ARTICLES_PATH}/${encodeURIComponent(ean13)}`, {
    method: 'DELETE',
  })
}

export function provisionStock(
  ean13: string,
  request: ProvisionStockRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}/provision`,
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
  )
}

export function submitInventory(
  ean13: string,
  request: InventoryRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}/inventory`,
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
  )
}

export function recordSale(
  ean13: string,
  request: SaleStockRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}/sale`,
    {
      method: 'POST',
      body: JSON.stringify(request),
    },
  )
}

export function updateBatchDlc(
  ean13: string,
  batchId: string,
  request: UpdateBatchDlcRequest,
): Promise<ArticleResponse> {
  return apiClient<ArticleResponse>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}/batches/${encodeURIComponent(batchId)}/dlc`,
    {
      method: 'PUT',
      body: JSON.stringify(request),
    },
  )
}

export function bulkProvisionStock(
  operations: BulkOperationRequest[],
): Promise<ArticleResponse[]> {
  return apiClient<ArticleResponse[]>(`${ARTICLES_PATH}/bulk-provision`, {
    method: 'POST',
    body: JSON.stringify(operations),
  })
}

export function bulkSubmitInventory(
  operations: BulkOperationRequest[],
): Promise<ArticleResponse[]> {
  return apiClient<ArticleResponse[]>(`${ARTICLES_PATH}/bulk-inventory`, {
    method: 'POST',
    body: JSON.stringify(operations),
  })
}

export function getArticleHistory(ean13: string): Promise<StockMovement[]> {
  return apiClient<StockMovement[]>(
    `${ARTICLES_PATH}/${encodeURIComponent(ean13)}/history`,
  )
}
