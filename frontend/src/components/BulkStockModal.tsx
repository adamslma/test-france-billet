import { useEffect, useState } from 'react'
import type { FormEvent, MouseEvent } from 'react'
import {
  bulkProvisionStock,
  bulkSubmitInventory,
} from '../services/articleService'
import type { ArticleResponse, BulkOperationRequest } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

export type BulkStockAction = 'provision' | 'inventory'

interface BulkStockModalProps {
  action: BulkStockAction
  articles: ArticleResponse[]
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function BulkStockModal({
  action,
  articles,
  onClose,
  onSuccess,
}: BulkStockModalProps) {
  const [quantities, setQuantities] = useState<Record<string, string>>({})
  const [expirationDates, setExpirationDates] = useState<Record<string, string>>({})
  const [batchQuantities, setBatchQuantities] = useState<
    Record<string, Record<string, string>>
  >({})
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const isProvisioning = action === 'provision'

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

  function buildOperations(): BulkOperationRequest[] | null {
    const operations: BulkOperationRequest[] = []

    for (const article of articles) {
      if (!isProvisioning && article.requiresExpirationDate) {
        const batches = article.batches ?? []
        const values = batchQuantities[article.ean13] ?? {}
        const hasCount = batches.some(
          (batch) => (values[batch.id] ?? '').trim() !== '',
        )

        if (!hasCount) {
          continue
        }

        const countedBatches = batches
          .filter((batch) => (values[batch.id] ?? '').trim() !== '')
          .map((batch) => ({
            batchId: batch.id,
            countedQuantity: Number(values[batch.id]),
          }))

        operations.push({
          ean13: article.ean13,
          countedBatches,
        })
        continue
      }

      const value = quantities[article.ean13]?.trim()
      if (!value) {
        continue
      }

      const quantity = Number(value)

      if (isProvisioning && article.requiresExpirationDate) {
        const expirationDate = expirationDates[article.ean13]
        operations.push({
          ean13: article.ean13,
          quantity,
          ...(expirationDate ? { expirationDate } : {}),
        })
      } else {
        operations.push({ ean13: article.ean13, quantity })
      }
    }

    if (operations.length === 0) {
      setError('Saisissez au moins une quantité.')
      return null
    }

    return operations
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)

    const operations = buildOperations()
    if (!operations) {
      return
    }

    setIsSubmitting(true)

    try {
      if (isProvisioning) {
        await bulkProvisionStock(operations)
      } else {
        await bulkSubmitInventory(operations)
      }
      await onSuccess()
    } catch (submitError) {
      setError(getErrorMessage(submitError))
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
        aria-labelledby="bulk-stock-modal-title"
        aria-modal="true"
        className="flex max-h-[calc(100vh-2rem)] w-full max-w-3xl flex-col rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <div>
          <h2 id="bulk-stock-modal-title" className="text-lg font-semibold text-gray-950">
            {isProvisioning ? 'Approvisionnement en masse' : 'Inventaire en masse'}
          </h2>
          <p className="mt-1 text-sm text-gray-600">
            Saisissez une quantité uniquement pour les articles à traiter.
          </p>
        </div>

        <form className="mt-5 flex min-h-0 flex-1 flex-col" onSubmit={handleSubmit}>
          <div className="overflow-y-auto border border-gray-200">
            <table className="min-w-full divide-y divide-gray-200 text-left text-sm">
              <thead className="sticky top-0 bg-gray-50 text-xs font-semibold uppercase text-gray-600">
                <tr>
                  <th className="px-4 py-3" scope="col">Article</th>
                  <th className="px-4 py-3 text-right" scope="col">Stock actuel</th>
                  {isProvisioning && (
                    <th className="px-4 py-3" scope="col">DLC du lot</th>
                  )}
                  <th className="px-4 py-3 text-right" scope="col">
                    {isProvisioning ? 'Quantité ajoutée' : 'Quantité comptée'}
                  </th>
                </tr>
              </thead>
              <tbody className="divide-y divide-gray-100">
                {articles.map((article) => (
                  <tr key={article.ean13}>
                    <td className="px-4 py-3">
                      <div className="font-medium text-gray-950">{article.name}</div>
                      <div className="font-mono text-xs text-gray-500">{article.ean13}</div>
                    </td>
                    <td className="px-4 py-3 text-right text-gray-700">
                      {article.currentStock}
                    </td>
                    {isProvisioning && (
                      <td className="px-4 py-3">
                        {article.requiresExpirationDate ? (
                          <input
                            aria-label={`DLC pour ${article.name}`}
                            className="w-40 rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                            disabled={isSubmitting}
                            onChange={(event) => {
                              setExpirationDates((current) => ({
                                ...current,
                                [article.ean13]: event.target.value,
                              }))
                              setError(null)
                            }}
                            type="date"
                            value={expirationDates[article.ean13] ?? ''}
                          />
                        ) : (
                          <span className="text-gray-400">—</span>
                        )}
                      </td>
                    )}
                    <td className="px-4 py-3 text-right">
                      {!isProvisioning && article.requiresExpirationDate ? (
                        <div className="space-y-2">
                          {(article.batches ?? []).length === 0 ? (
                            <span className="text-xs text-gray-400">Aucun lot</span>
                          ) : (article.batches ?? []).map((batch) => (
                            <label
                              className="flex items-center justify-end gap-2"
                              key={batch.id}
                            >
                              <span className="text-xs text-gray-500">
                                {batch.id.slice(0, 6)}
                              </span>
                              <input
                                aria-label={`Quantité du lot ${batch.id} pour ${article.name}`}
                                className="w-24 rounded border border-gray-300 px-3 py-2 text-right outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                                disabled={isSubmitting}
                                inputMode="numeric"
                                onChange={(event) => {
                                  setBatchQuantities((current) => ({
                                    ...current,
                                    [article.ean13]: {
                                      ...current[article.ean13],
                                      [batch.id]: event.target.value,
                                    },
                                  }))
                                  setError(null)
                                }}
                                placeholder={String(batch.remainingQuantity)}
                                step="1"
                                type="number"
                                value={batchQuantities[article.ean13]?.[batch.id] ?? ''}
                              />
                            </label>
                          ))}
                        </div>
                      ) : (
                        <input
                          aria-label={`Quantité pour ${article.name}`}
                          className="w-28 rounded border border-gray-300 px-3 py-2 text-right outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                          disabled={isSubmitting}
                          inputMode="numeric"
                          onChange={(event) => {
                            setQuantities((current) => ({
                              ...current,
                              [article.ean13]: event.target.value,
                            }))
                            setError(null)
                          }}
                          placeholder="—"
                          step="1"
                          type="number"
                          value={quantities[article.ean13] ?? ''}
                        />
                      )}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>

          {error && <p className="mt-3 text-sm text-red-700" role="alert">{error}</p>}

          <div className="mt-5 flex justify-end gap-3">
            <button
              className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
              disabled={isSubmitting}
              onClick={onClose}
              type="button"
            >
              Annuler
            </button>
            <button
              className="rounded bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 disabled:opacity-60"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Enregistrement...' : 'Enregistrer'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
