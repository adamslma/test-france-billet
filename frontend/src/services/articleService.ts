import { apiClient } from '../api/apiClient'
import type {
  ArticleResponse,
  CreateArticleRequest,
  InventoryRequest,
  ProvisionStockRequest,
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
