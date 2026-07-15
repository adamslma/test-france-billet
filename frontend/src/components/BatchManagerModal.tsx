import { useEffect, useState } from 'react'
import type { MouseEvent } from 'react'
import { updateBatchDlc } from '../services/articleService'
import type { ArticleResponse } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

interface BatchManagerModalProps {
  article: ArticleResponse
  onClose: () => void
  onSuccess: () => Promise<void>
}

const dateFormatter = new Intl.DateTimeFormat('fr-FR', {
  dateStyle: 'medium',
  timeZone: 'UTC',
})

function toDateInputValue(expirationDate: string): string {
  return expirationDate.slice(0, 10)
}

function formatExpirationDate(expirationDate: string): string {
  const dateValue = toDateInputValue(expirationDate)
  const date = new Date(`${dateValue}T00:00:00Z`)

  return Number.isNaN(date.getTime())
    ? expirationDate
    : dateFormatter.format(date)
}

export function BatchManagerModal({
  article,
  onClose,
  onSuccess,
}: BatchManagerModalProps) {
  const batches = article.batches ?? []
  const [editingBatchId, setEditingBatchId] = useState<string | null>(null)
  const [newExpirationDate, setNewExpirationDate] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)

  useEffect(() => {
    function handleKeyDown(event: KeyboardEvent) {
      if (event.key === 'Escape' && !isSubmitting) {
        onClose()
      }
    }

    document.addEventListener('keydown', handleKeyDown)
    return () => document.removeEventListener('keydown', handleKeyDown)
  }, [isSubmitting, onClose])

  function handleBackdropClick(event: MouseEvent<HTMLDivElement>) {
    if (event.target === event.currentTarget && !isSubmitting) {
      onClose()
    }
  }

  function startEditing(batchId: string, expirationDate: string) {
    setEditingBatchId(batchId)
    setNewExpirationDate(toDateInputValue(expirationDate))
    setError(null)
  }

  function cancelEditing() {
    if (isSubmitting) {
      return
    }

    setEditingBatchId(null)
    setNewExpirationDate('')
    setError(null)
  }

  async function saveExpirationDate(batchId: string) {
    setError(null)
    setIsSubmitting(true)

    try {
      await updateBatchDlc(article.ean13, batchId, {
        newExpirationDate,
      })
      await onSuccess()
    } catch (saveError) {
      setError(getErrorMessage(saveError))
      setIsSubmitting(false)
    }
  }

  return (
    <div
      className="fixed inset-0 z-50 flex items-center justify-center bg-gray-950/50 p-4"
      onMouseDown={handleBackdropClick}
      role="presentation"
    >
      <div
        aria-describedby="batch-manager-description"
        aria-labelledby="batch-manager-title"
        aria-modal="true"
        className="w-full max-w-2xl rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <div className="flex items-start justify-between gap-4">
          <div>
            <h2 id="batch-manager-title" className="text-lg font-semibold text-gray-950">
              Lots alimentaires
            </h2>
            <p id="batch-manager-description" className="mt-1 text-sm text-gray-600">
              {article.name} · EAN {article.ean13}
            </p>
          </div>
          <span className="rounded bg-emerald-50 px-2 py-1 text-xs font-semibold text-emerald-800">
            Stock vendable : {article.sellableStock}
          </span>
        </div>

        <div className="mt-5 overflow-x-auto border border-gray-200">
          <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
            <thead className="bg-gray-50 text-xs font-semibold uppercase text-gray-600">
              <tr>
                <th className="px-4 py-3 text-right" scope="col">Quantité restante</th>
                <th className="px-4 py-3" scope="col">DLC</th>
                <th className="px-4 py-3 text-right" scope="col">Action</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-gray-100">
              {batches.length === 0 ? (
                <tr>
                  <td className="px-4 py-6 text-center text-gray-500" colSpan={3}>
                    Aucun lot alimentaire n'est disponible pour cet article.
                  </td>
                </tr>
              ) : (
                batches.map((batch) => {
                  const isEditing = editingBatchId === batch.id

                  return (
                    <tr key={batch.id}>
                      <td className="px-4 py-3 text-right font-medium text-gray-950">
                        {batch.remainingQuantity}
                      </td>
                      <td className="px-4 py-3 text-gray-700">
                        {isEditing ? (
                          <input
                            aria-label={`Nouvelle DLC du lot ${batch.id}`}
                            className="rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                            disabled={isSubmitting}
                            onChange={(event) => setNewExpirationDate(event.target.value)}
                            required
                            type="date"
                            value={newExpirationDate}
                          />
                        ) : (
                          <>
                            <time dateTime={toDateInputValue(batch.expirationDate)}>
                              {formatExpirationDate(batch.expirationDate)}
                            </time>
                            {batch.isExpired && (
                              <span className="ml-2 rounded bg-red-50 px-2 py-1 text-xs font-medium text-red-700">
                                Expiré
                              </span>
                            )}
                          </>
                        )}
                      </td>
                      <td className="px-4 py-3 text-right">
                        {isEditing ? (
                          <div className="flex justify-end gap-2">
                            <button
                              className="rounded bg-emerald-700 px-3 py-2 text-xs font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
                              disabled={isSubmitting}
                              onClick={() => void saveExpirationDate(batch.id)}
                              type="button"
                            >
                              Valider
                            </button>
                            <button
                              className="rounded border border-gray-300 bg-white px-3 py-2 text-xs font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
                              disabled={isSubmitting}
                              onClick={cancelEditing}
                              type="button"
                            >
                              Annuler
                            </button>
                          </div>
                        ) : (
                          <button
                            className="rounded border border-blue-200 bg-blue-50 px-3 py-2 text-xs font-medium text-blue-800 hover:bg-blue-100 disabled:opacity-60"
                            disabled={isSubmitting}
                            onClick={() => startEditing(batch.id, batch.expirationDate)}
                            type="button"
                          >
                            Modifier DLC
                          </button>
                        )}
                      </td>
                    </tr>
                  )
                })
              )}
            </tbody>
          </table>
        </div>

        {error && <p className="mt-3 text-sm text-red-700" role="alert">{error}</p>}

        <div className="mt-5 flex justify-end">
          <button
            className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
            disabled={isSubmitting}
            onClick={onClose}
            type="button"
          >
            Fermer
          </button>
        </div>
      </div>
    </div>
  )
}
