import { useEffect, useState } from 'react'
import type { MouseEvent } from 'react'
import { getArticleHistory } from '../services/articleService'
import type { ArticleResponse, MovementType, StockMovement } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

interface HistoryModalProps {
  article: ArticleResponse
  onClose: () => void
}

const dateFormatter = new Intl.DateTimeFormat('fr-FR', {
  dateStyle: 'short',
  timeStyle: 'short',
})

const movementLabels: Record<MovementType, string> = {
  provisioning: 'Approvisionnement',
  sale: 'Vente',
  inventoryAdjustment: 'Inventaire',
}

export function HistoryModal({ article, onClose }: HistoryModalProps) {
  const [movements, setMovements] = useState<StockMovement[]>([])
  const [isLoading, setIsLoading] = useState(true)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    let isActive = true

    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape') {
        onClose()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    void getArticleHistory(article.ean13)
      .then((history) => {
        if (isActive) {
          setMovements(history)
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
      document.removeEventListener('keydown', handleKeyDown)
    }
  }, [article.ean13, onClose])

  function handleBackdropClick(event: MouseEvent<HTMLDivElement>) {
    if (event.target === event.currentTarget) {
      onClose()
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-gray-950/50 p-4"
      onMouseDown={handleBackdropClick}
      role="presentation"
    >
      <div
        aria-labelledby="history-modal-title"
        aria-modal="true"
        className="max-h-[calc(100vh-2rem)] w-full max-w-2xl overflow-y-auto rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 id="history-modal-title" className="text-lg font-semibold text-gray-950">
              Historique des mouvements
            </h2>
            <p className="mt-1 text-sm text-gray-600">
              {article.name} · EAN {article.ean13}
            </p>
          </div>
          <button
            aria-label="Fermer l'historique"
            className="text-2xl leading-none text-gray-400 hover:text-gray-700"
            onClick={onClose}
            type="button"
          >
            ×
          </button>
        </div>

        <div className="mt-5 overflow-hidden border border-gray-200">
          <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
            <thead className="bg-gray-50 text-xs font-semibold uppercase text-gray-600">
              <tr>
                <th className="px-4 py-3">Date</th>
                <th className="px-4 py-3">Type d'opération</th>
                <th className="px-4 py-3 text-right">Quantité</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {isLoading ? (
                <tr><td className="px-4 py-8 text-center text-gray-500" colSpan={3}>Chargement...</td></tr>
              ) : error ? (
                <tr><td className="px-4 py-8 text-center text-red-700" colSpan={3}>{error}</td></tr>
              ) : movements.length === 0 ? (
                <tr><td className="px-4 py-8 text-center text-gray-500" colSpan={3}>Aucun mouvement enregistré.</td></tr>
              ) : (
                movements.map((movement, index) => (
                  <tr key={`${movement.occurredAt}-${movement.type}-${index}`}>
                    <td className="whitespace-nowrap px-4 py-3 text-gray-600">
                      {dateFormatter.format(new Date(movement.occurredAt))}
                    </td>
                    <td className="px-4 py-3 font-medium text-gray-900">
                      {movementLabels[movement.type]}
                    </td>
                    <td className="px-4 py-3 text-right font-semibold text-gray-900">
                      {movement.type === 'sale' ? `-${movement.quantity}` : movement.quantity}
                    </td>
                  </tr>
                ))
              )}
            </tbody>
          </table>
        </div>
      </div>
    </div>
  )
}
