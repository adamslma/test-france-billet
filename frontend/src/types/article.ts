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

export interface FoodBatch {
  id: string
  remainingQuantity: number
  expirationDate: string
  isExpired: boolean
}

export interface BatchInventoryCount {
  batchId: string
  countedQuantity: number
}

export interface Article {
  ean13: string
  name: string
  priceHt: number
  priceTtc: number
  currentStock: number
  sellableStock: number
  canBeSold: boolean
  maximumSaleQuantity: number
  requiresExpirationDate: boolean
  articleType: 'FoodArticle' | 'NonFoodArticle'
  batches: FoodBatch[] | null
  consumptionType: ConsumptionType | null
  packagingLevel: PackagingLevel | null
}

export interface FoodArticle extends Article {
  articleType: 'FoodArticle'
  batches: FoodBatch[]
  consumptionType: ConsumptionType
  packagingLevel: null
}

export interface NonFoodArticle extends Article {
  articleType: 'NonFoodArticle'
  batches: null
  consumptionType: null
  packagingLevel: PackagingLevel
}

export type ArticleResponse = FoodArticle | NonFoodArticle

export interface CreateFoodArticleRequest {
  ean13: string
  name: string
  priceHt: number
  type: 'food'
  initialQuantity: number | null
  initialExpirationDate: string | null
  consumptionType: ConsumptionType
  packagingLevel?: null
}

export interface CreateNonFoodArticleRequest {
  ean13: string
  name: string
  priceHt: number
  type: 'nonFood'
  initialQuantity?: null
  initialExpirationDate?: null
  consumptionType?: null
  packagingLevel: PackagingLevel
}

export type CreateArticleRequest =
  | CreateFoodArticleRequest
  | CreateNonFoodArticleRequest

export interface ProvisionStockRequest {
  quantity: number
  expirationDate?: string
}

export type InventoryRequest =
  | {
      countedQuantity: number
      countedBatches?: null
    }
  | {
      countedQuantity?: null
      countedBatches: BatchInventoryCount[]
    }

export interface SaleStockRequest {
  quantity: number
}

export interface UpdateBatchDlcRequest {
  newExpirationDate: string
}

export interface UpdateFoodArticleRequest {
  name: string
  priceHt: number
  type: 'food'
  consumptionType: ConsumptionType
  packagingLevel?: null
}

export interface UpdateNonFoodArticleRequest {
  name: string
  priceHt: number
  type: 'nonFood'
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
  quantity?: number
  expirationDate?: string
  countedBatches?: BatchInventoryCount[]
}
