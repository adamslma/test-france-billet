import { useCallback, useEffect, useState } from 'react'
import { getArticles, searchArticles } from '../services/articleService'
import type {
  ArticleResponse,
  ArticleSearchCriteria,
} from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'
import { ArticleCreateModal } from './ArticleCreateModal'
import { ArticleEditModal } from './ArticleEditModal'
import { ArticleSearchBar } from './ArticleSearchBar'
import {
  BulkStockModal,
  type BulkStockAction,
} from './BulkStockModal'
import { BatchManagerModal } from './BatchManagerModal'
import { DeleteArticleModal } from './DeleteArticleModal'
import { HistoryModal } from './HistoryModal'
import { StockModal, type StockAction } from './StockModal'

interface SelectedStockAction {
  article: ArticleResponse
  action: StockAction
}

const currencyFormatter = new Intl.NumberFormat('fr-FR', {
  style: 'currency',
  currency: 'EUR',
})

function hasCriteria(criteria: ArticleSearchCriteria): boolean {
  return Boolean(criteria.name?.trim() || criteria.ean?.trim() || criteria.articleType)
}

function fetchArticles(criteria: ArticleSearchCriteria) {
  return hasCriteria(criteria) ? searchArticles(criteria) : getArticles()
}

export function ArticleList() {
  const [articles, setArticles] = useState<ArticleResponse[]>([])
  const [activeCriteria, setActiveCriteria] = useState<ArticleSearchCriteria>({})
  const [selectedStockAction, setSelectedStockAction] =
    useState<SelectedStockAction | null>(null)
  const [editingArticle, setEditingArticle] = useState<ArticleResponse | null>(null)
  const [historyArticle, setHistoryArticle] = useState<ArticleResponse | null>(null)
  const [batchArticle, setBatchArticle] = useState<ArticleResponse | null>(null)
  const [deletingArticle, setDeletingArticle] = useState<ArticleResponse | null>(null)
  const [isCreating, setIsCreating] = useState(false)
  const [bulkAction, setBulkAction] = useState<BulkStockAction | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const loadArticles = useCallback(async (criteria: ArticleSearchCriteria) => {
    setError(null)
    setIsLoading(true)

    try {
      setArticles(await fetchArticles(criteria))
    } catch (loadError) {
      setError(getErrorMessage(loadError))
    } finally {
      setIsLoading(false)
    }
  }, [])

  useEffect(() => {
    let isActive = true

    void getArticles()
      .then((loadedArticles) => {
        if (isActive) {
          setArticles(loadedArticles)
        }
      })
      .catch((loadError: unknown) => {
        if (isActive) {
          setError(getErrorMessage(loadError))
        }
      })
      .finally(() => {
        if (isActive) {
          setIsLoading(false)
        }
      })

    return () => {
      isActive = false
    }
  }, [])

  function handleSearch(criteria: ArticleSearchCriteria) {
    setActiveCriteria(criteria)
    void loadArticles(criteria)
  }

  async function handleMutationSuccess() {
    setSelectedStockAction(null)
    setEditingArticle(null)
    setDeletingArticle(null)
    setBatchArticle(null)
    setIsCreating(false)
    setBulkAction(null)
    await loadArticles(activeCriteria)
  }

  return (
    <section aria-labelledby="articles-heading">
      <div className="mb-5 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
        <div>
          <h2 id="articles-heading" className="text-lg font-semibold text-gray-950">
            Articles
          </h2>
          <p className="mt-1 text-sm text-gray-600">
            Consultez les stocks et enregistrez les mouvements.
          </p>
        </div>
        <div className="flex flex-wrap gap-2">
          <button
            className="rounded border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
            disabled={articles.length === 0 || isLoading}
            onClick={() => setBulkAction('provision')}
            type="button"
          >
            Approvisionnement en masse
          </button>
          <button
            className="rounded border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
            disabled={articles.length === 0 || isLoading}
            onClick={() => setBulkAction('inventory')}
            type="button"
          >
            Inventaire en masse
          </button>
          <button
            className="rounded bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800"
            onClick={() => setIsCreating(true)}
            type="button"
          >
            Ajouter un article
          </button>
        </div>
      </div>

      <ArticleSearchBar isSearching={isLoading} onSearch={handleSearch} />

      {error && (
        <div
          className="mb-4 flex items-center justify-between gap-4 border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800"
          role="alert"
        >
          <span>{error}</span>
          <button
            className="shrink-0 font-medium underline underline-offset-2 hover:text-red-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-red-700"
            onClick={() => void loadArticles(activeCriteria)}
            type="button"
          >
            Réessayer
          </button>
        </div>
      )}

      <div className="overflow-hidden border border-gray-200 bg-white shadow-sm">
        <div className="overflow-x-auto">
          <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
            <thead className="bg-gray-50 text-xs font-semibold uppercase text-gray-600">
              <tr>
                <th className="px-4 py-3" scope="col">EAN</th>
                <th className="px-4 py-3" scope="col">Nom</th>
                <th className="px-4 py-3 text-right" scope="col">Prix HT</th>
                <th className="px-4 py-3 text-right" scope="col">Prix TTC</th>
                <th className="px-4 py-3 text-right" scope="col">Stock actuel</th>
                <th className="px-4 py-3 text-right" scope="col">Stock vendable</th>
                <th className="px-4 py-3 text-right" scope="col">Actions</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {isLoading ? (
                <tr>
                  <td className="px-4 py-10 text-center text-gray-500" colSpan={7}>
                    Chargement des articles...
                  </td>
                </tr>
              ) : articles.length === 0 ? (
                <tr>
                  <td className="px-4 py-10 text-center text-gray-500" colSpan={7}>
                    Aucun article ne correspond aux critères.
                  </td>
                </tr>
              ) : (
                articles.map((article) => (
                  <tr className="align-top hover:bg-gray-50" key={article.ean13}>
                    <td className="whitespace-nowrap px-4 py-4 font-mono text-gray-600">
                      {article.ean13}
                    </td>
                    <td className="px-4 py-4 font-medium text-gray-950">
                      {article.name}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right text-gray-700">
                      {currencyFormatter.format(article.priceHt)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right text-gray-700">
                      {currencyFormatter.format(article.priceTtc)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right">
                      <StockBadge value={article.currentStock} />
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right">
                      <StockBadge value={article.sellableStock} />
                    </td>
                    <td className="px-4 py-4">
                      <div className="flex min-w-96 flex-wrap justify-end gap-2">
                        <button
                          className="rounded bg-emerald-700 px-3 py-2 text-xs font-medium text-white hover:bg-emerald-800"
                          onClick={() =>
                            setSelectedStockAction({ article, action: 'provision' })
                          }
                          type="button"
                        >
                          Approvisionner
                        </button>
                        <button
                          className="rounded border border-orange-200 bg-orange-50 px-3 py-2 text-xs font-medium text-orange-800 hover:bg-orange-100 disabled:cursor-not-allowed disabled:opacity-50"
                          disabled={!article.canBeSold}
                          onClick={() =>
                            setSelectedStockAction({ article, action: 'sale' })
                          }
                          type="button"
                        >
                          Enregistrer une vente
                        </button>
                        <button
                          className="rounded border border-gray-300 bg-white px-3 py-2 text-xs font-medium text-gray-700 hover:bg-gray-100"
                          onClick={() =>
                            setSelectedStockAction({ article, action: 'inventory' })
                          }
                          type="button"
                        >
                          Faire l'inventaire
                        </button>
                        <button
                          className="rounded border border-blue-200 bg-blue-50 px-3 py-2 text-xs font-medium text-blue-800 hover:bg-blue-100"
                          onClick={() => setEditingArticle(article)}
                          type="button"
                        >
                          Modifier
                        </button>
                        {article.requiresExpirationDate && (
                          <button
                            className="rounded border border-violet-200 bg-violet-50 px-3 py-2 text-xs font-medium text-violet-800 hover:bg-violet-100"
                            onClick={() => setBatchArticle(article)}
                            type="button"
                          >
                            Gérer les lots
                          </button>
                        )}
                        <button
                          className="rounded border border-gray-300 bg-white px-3 py-2 text-xs font-medium text-gray-700 hover:bg-gray-100"
                          onClick={() => setHistoryArticle(article)}
                          type="button"
                        >
                          Voir l'historique
                        </button>
                        <button
                          className="rounded border border-red-200 bg-red-50 px-3 py-2 text-xs font-medium text-red-700 hover:bg-red-100"
                          onClick={() => setDeletingArticle(article)}
                          type="button"
                        >
                          Supprimer
                        </button>
                      </div>
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>

      {selectedStockAction && (
        <StockModal
          action={selectedStockAction.action}
          article={selectedStockAction.article}
          onClose={() => setSelectedStockAction(null)}
          onSuccess={handleMutationSuccess}
        />
      )}

      {isCreating && (
        <ArticleCreateModal
          onClose={() => setIsCreating(false)}
          onSuccess={handleMutationSuccess}
        />
      )}

      {bulkAction && (
        <BulkStockModal
          action={bulkAction}
          articles={articles}
          onClose={() => setBulkAction(null)}
          onSuccess={handleMutationSuccess}
        />
      )}

      {editingArticle && (
        <ArticleEditModal
          article={editingArticle}
          onClose={() => setEditingArticle(null)}
          onSuccess={handleMutationSuccess}
        />
      )}

      {historyArticle && (
        <HistoryModal
          article={historyArticle}
          onClose={() => setHistoryArticle(null)}
        />
      )}

      {batchArticle && (
        <BatchManagerModal
          article={batchArticle}
          onClose={() => setBatchArticle(null)}
          onSuccess={handleMutationSuccess}
        />
      )}

      {deletingArticle && (
        <DeleteArticleModal
          article={deletingArticle}
          onClose={() => setDeletingArticle(null)}
          onSuccess={handleMutationSuccess}
        />
      )}
    </section>
  )
}

interface StockBadgeProps {
  value: number
  isUnavailable?: boolean
}

function StockBadge({ value, isUnavailable = false }: StockBadgeProps) {
  const colors = isUnavailable
    ? 'bg-amber-50 text-amber-800'
    : value > 0
      ? 'bg-emerald-50 text-emerald-700'
      : 'bg-gray-100 text-gray-700'

  return (
    <span className={`inline-flex min-w-10 justify-center rounded px-2 py-1 text-xs font-semibold ${colors}`}>
      {value}
    </span>
  )
}
