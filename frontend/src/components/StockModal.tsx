import { useEffect, useRef, useState } from 'react'
import type { FormEvent, MouseEvent } from 'react'
import {
  provisionStock,
  recordSale,
  submitInventory,
} from '../services/articleService'
import type { ArticleResponse } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

export type StockAction = 'provision' | 'inventory' | 'sale'

interface StockModalProps {
  action: StockAction
  article: ArticleResponse
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function StockModal({
  action,
  article,
  onClose,
  onSuccess,
}: StockModalProps) {
  const [quantity, setQuantity] = useState('')
  const [expirationDate, setExpirationDate] = useState('')
  const batches = article.batches ?? []
  const [batchQuantities, setBatchQuantities] = useState<Record<string, string>>(
    () => Object.fromEntries(
      batches.map((batch) => [batch.id, String(batch.remainingQuantity)]),
    ),
  )
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const inputRef = useRef<HTMLInputElement>(null)
  const isProvisioning = action === 'provision'
  const isInventory = action === 'inventory'
  const requiresExpirationDate =
    isProvisioning && article.requiresExpirationDate
  const requiresBatchCounts =
    isInventory && article.requiresExpirationDate
  const title = isProvisioning
    ? 'Approvisionner le stock'
    : isInventory
      ? "Faire l'inventaire"
      : 'Enregistrer une vente'

  useEffect(() => {
    inputRef.current?.focus()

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

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    setError(null)

    const parsedQuantity = requiresBatchCounts ? null : Number(quantity)
    const countedBatches = requiresBatchCounts
      ? batches.map((batch) => ({
        batchId: batch.id,
        countedQuantity: Number(batchQuantities[batch.id]?.trim() ?? ''),
      }))
      : null

    setIsSubmitting(true)

    try {
      if (isProvisioning) {
        await provisionStock(article.ean13, {
          quantity: parsedQuantity!,
          ...(requiresExpirationDate ? { expirationDate } : {}),
        })
      } else if (isInventory) {
        await submitInventory(
          article.ean13,
          requiresBatchCounts
            ? { countedBatches: countedBatches ?? [] }
            : { countedQuantity: parsedQuantity! },
        )
      } else {
        await recordSale(article.ean13, { quantity: parsedQuantity! })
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
        aria-describedby="stock-modal-description"
        aria-labelledby="stock-modal-title"
        aria-modal="true"
        className="w-full max-w-md rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <div className="mb-5">
          <h2
            id="stock-modal-title"
            className="text-lg font-semibold text-gray-950"
          >
            {title}
          </h2>
          <p
            id="stock-modal-description"
            className="mt-1 text-sm text-gray-600"
          >
            {article.name} · EAN {article.ean13}
          </p>
        </div>

        <form onSubmit={handleSubmit}>
          {requiresBatchCounts ? (
            <div className="space-y-3">
              <p className="text-sm font-medium text-gray-800">
                Quantité physique comptée par lot
              </p>
              {batches.length === 0 ? (
                <p className="text-sm text-gray-500">
                  Aucun lot : l'inventaire enregistrera un stock nul.
                </p>
              ) : batches.map((batch) => (
                <label
                  className="grid grid-cols-[1fr_8rem] items-center gap-3"
                  key={batch.id}
                >
                  <span className="text-sm text-gray-700">
                    Lot {batch.id.slice(0, 8)} · DLC {batch.expirationDate.slice(0, 10)}
                  </span>
                  <input
                    aria-describedby={error ? 'stock-modal-error' : undefined}
                    className="w-full rounded border border-gray-300 px-3 py-2 text-right text-gray-950 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                    disabled={isSubmitting}
                    inputMode="numeric"
                    onChange={(event) => {
                      setBatchQuantities((current) => ({
                        ...current,
                        [batch.id]: event.target.value,
                      }))
                      setError(null)
                    }}
                    required
                    step="1"
                    type="number"
                    value={batchQuantities[batch.id] ?? ''}
                  />
                </label>
              ))}
            </div>
          ) : (
            <>
              <label
                className="mb-2 block text-sm font-medium text-gray-800"
                htmlFor="stock-quantity"
              >
                {isProvisioning
                  ? 'Quantité à ajouter'
                  : isInventory
                    ? 'Quantité comptée'
                    : 'Quantité vendue'}
              </label>
              <input
                aria-describedby={error ? 'stock-modal-error' : undefined}
                className="w-full rounded border border-gray-300 px-3 py-2 text-gray-950 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                disabled={isSubmitting}
                id="stock-quantity"
                inputMode="numeric"
                max={action === 'sale' ? article.maximumSaleQuantity : undefined}
                name="quantity"
                onChange={(event) => {
                  setQuantity(event.target.value)
                  setError(null)
                }}
                placeholder="0"
                ref={inputRef}
                required
                step="1"
                type="number"
                value={quantity}
              />
            </>
          )}

          {requiresExpirationDate && (
            <div className="mt-4">
              <label
                className="mb-2 block text-sm font-medium text-gray-800"
                htmlFor="stock-expiration-date"
              >
                Date limite de consommation
              </label>
              <input
                aria-describedby={error ? 'stock-modal-error' : undefined}
                className="w-full rounded border border-gray-300 px-3 py-2 text-gray-950 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100 disabled:bg-gray-100"
                disabled={isSubmitting}
                id="stock-expiration-date"
                name="expirationDate"
                onChange={(event) => {
                  setExpirationDate(event.target.value)
                  setError(null)
                }}
                required
                type="date"
                value={expirationDate}
              />
            </div>
          )}

          {error && (
            <p
              className="mt-2 text-sm text-red-700"
              id="stock-modal-error"
              role="alert"
            >
              {error}
            </p>
          )}

          <div className="mt-6 flex justify-end gap-3">
            <button
              className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-700 disabled:cursor-not-allowed disabled:opacity-60"
              disabled={isSubmitting}
              onClick={onClose}
              type="button"
            >
              Annuler
            </button>
            <button
              className="rounded bg-emerald-700 px-4 py-2 text-sm font-medium text-white hover:bg-emerald-800 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-emerald-700 disabled:cursor-not-allowed disabled:opacity-60"
              disabled={isSubmitting}
              type="submit"
            >
              {isSubmitting ? 'Enregistrement...' : 'Confirmer'}
            </button>
          </div>
        </form>
      </div>
    </div>
  )
}
