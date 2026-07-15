export type ConsumptionType = 'takeaway' | 'dineIn' | 'both'

export type PackagingLevel = 'new' | 'refurbished' | 'unsalable'

export type MovementType =
  | 'provisioning'
  | 'sale'
  | 'inventoryAdjustment'

export interface StockMovement {
  type: MovementType
  quantity: number
  occurredAt: string
}

export interface Article {
  ean13: string
  name: string
  priceHt: number
  priceTtc: number
  currentStock: number
  sellableStock: number
  articleType: 'FoodArticle' | 'NonFoodArticle'
  expirationDate: string | null
  consumptionType: ConsumptionType | null
  packagingLevel: PackagingLevel | null
}

export interface FoodArticle extends Article {
  articleType: 'FoodArticle'
  expirationDate: string
  consumptionType: ConsumptionType
  packagingLevel: null
}

export interface NonFoodArticle extends Article {
  articleType: 'NonFoodArticle'
  expirationDate: null
  consumptionType: null
  packagingLevel: PackagingLevel
}

export type ArticleResponse = FoodArticle | NonFoodArticle

export interface CreateFoodArticleRequest {
  ean13: string
  name: string
  priceHt: number
  type: 'food'
  expirationDate: string
  consumptionType: ConsumptionType
  packagingLevel?: null
}

export interface CreateNonFoodArticleRequest {
  ean13: string
  name: string
  priceHt: number
  type: 'nonFood'
  expirationDate?: null
  consumptionType?: null
  packagingLevel: PackagingLevel
}

export type CreateArticleRequest =
  | CreateFoodArticleRequest
  | CreateNonFoodArticleRequest

export interface ProvisionStockRequest {
  quantity: number
}

export interface InventoryRequest {
  countedQuantity: number
}

export interface SaleStockRequest {
  quantity: number
}

export interface UpdateFoodArticleRequest {
  name: string
  priceHt: number
  type: 'food'
  expirationDate: string
  consumptionType: ConsumptionType
  packagingLevel?: null
}

export interface UpdateNonFoodArticleRequest {
  name: string
  priceHt: number
  type: 'nonFood'
  expirationDate?: null
  consumptionType?: null
  packagingLevel: PackagingLevel
}

export type UpdateArticleRequest =
  | UpdateFoodArticleRequest
  | UpdateNonFoodArticleRequest

export interface ArticleSearchCriteria {
  name?: string
  ean?: string
  articleType?: Article['articleType']
}

export interface BulkOperationRequest {
  ean13: string
  quantity: number
}
