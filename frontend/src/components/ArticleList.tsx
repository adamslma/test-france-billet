import { useCallback, useEffect, useState } from 'react'
import { ApiError } from '../api/apiClient'
import { getArticles } from '../services/articleService'
import type { ArticleResponse } from '../types/article'
import { StockModal, type StockAction } from './StockModal'

interface SelectedAction {
  article: ArticleResponse
  action: StockAction
}

const currencyFormatter = new Intl.NumberFormat('fr-FR', {
  style: 'currency',
  currency: 'EUR',
})

function getErrorMessage(error: unknown): string {
  if (error instanceof ApiError || error instanceof Error) {
    return error.message
  }

  return 'Une erreur inattendue est survenue.'
}

export function ArticleList() {
  const [articles, setArticles] = useState<ArticleResponse[]>([])
  const [selectedAction, setSelectedAction] =
    useState<SelectedAction | null>(null)
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  const loadArticles = useCallback(async () => {
    setError(null)

    try {
      setArticles(await getArticles())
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

  async function handleActionSuccess() {
    setSelectedAction(null)
    await loadArticles()
  }

  return (
    <section aria-labelledby="articles-heading">
      <div className="mb-5">
        <h2
          id="articles-heading"
          className="text-lg font-semibold text-gray-950"
        >
          Articles
        </h2>
        <p className="mt-1 text-sm text-gray-600">
          Consultez les stocks et enregistrez les mouvements.
        </p>
      </div>

      {error && (
        <div
          className="mb-4 flex items-center justify-between gap-4 border border-red-200 bg-red-50 px-4 py-3 text-sm text-red-800"
          role="alert"
        >
          <span>{error}</span>
          <button
            type="button"
            className="shrink-0 font-medium underline underline-offset-2 hover:text-red-950 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-red-700"
            onClick={() => void loadArticles()}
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
                <th className="px-4 py-3" scope="col">
                  EAN
                </th>
                <th className="px-4 py-3" scope="col">
                  Nom
                </th>
                <th className="px-4 py-3 text-right" scope="col">
                  Prix TTC
                </th>
                <th className="px-4 py-3 text-right" scope="col">
                  Stock
                </th>
                <th className="px-4 py-3 text-right" scope="col">
                  Actions
                </th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {isLoading ? (
                <tr>
                  <td className="px-4 py-10 text-center text-gray-500" colSpan={5}>
                    Chargement des articles...
                  </td>
                </tr>
              ) : articles.length === 0 ? (
                <tr>
                  <td className="px-4 py-10 text-center text-gray-500" colSpan={5}>
                    Aucun article disponible.
                  </td>
                </tr>
              ) : (
                articles.map((article) => (
                  <tr className="hover:bg-gray-50" key={article.ean13}>
                    <td className="whitespace-nowrap px-4 py-4 font-mono text-gray-600">
                      {article.ean13}
                    </td>
                    <td className="px-4 py-4 font-medium text-gray-950">
                      {article.name}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right text-gray-700">
                      {currencyFormatter.format(article.priceTtc)}
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right">
                      <span
                        className={`inline-flex min-w-10 justify-center rounded px-2 py-1 text-xs font-semibold ${
                          article.currentStock > 0
                            ? 'bg-emerald-50 text-emerald-700'
                            : 'bg-gray-100 text-gray-700'
                        }`}
                      >
                        {article.currentStock}
                      </span>
                    </td>
                    <td className="whitespace-nowrap px-4 py-4 text-right">
                      <div className="flex justify-end gap-2">
                        <button
                          type="button"
                          className="rounded bg-emerald-700 px-3 py-2 text-xs font-medium text-white hover:bg-emerald-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-700"
                          onClick={() =>
                            setSelectedAction({ article, action: 'provision' })
                          }
                        >
                          Approvisionner
                        </button>
                        <button
                          type="button"
                          className="rounded border border-gray-300 bg-white px-3 py-2 text-xs font-medium text-gray-700 hover:bg-gray-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-700"
                          onClick={() =>
                            setSelectedAction({ article, action: 'inventory' })
                          }
                        >
                          Faire l'inventaire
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

      {selectedAction && (
        <StockModal
          action={selectedAction.action}
          article={selectedAction.article}
          onClose={() => setSelectedAction(null)}
          onSuccess={handleActionSuccess}
        />
      )}
    </section>
  )
}
