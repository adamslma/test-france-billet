import { useEffect, useRef, useState } from 'react'
import type { FormEvent, MouseEvent } from 'react'
import { updateArticle } from '../services/articleService'
import type {
  ArticleResponse,
  ConsumptionType,
  PackagingLevel,
  UpdateArticleRequest,
} from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

interface ArticleEditModalProps {
  article: ArticleResponse
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function ArticleEditModal({
  article,
  onClose,
  onSuccess,
}: ArticleEditModalProps) {
  const [name, setName] = useState(article.name)
  const [priceHt, setPriceHt] = useState(String(article.priceHt))
  const [expirationDate, setExpirationDate] = useState(
    article.expirationDate ?? '',
  )
  const [consumptionType, setConsumptionType] = useState<ConsumptionType>(
    article.consumptionType ?? 'takeaway',
  )
  const [packagingLevel, setPackagingLevel] = useState<PackagingLevel>(
    article.packagingLevel ?? 'new',
  )
  const [error, setError] = useState<string | null>(null)
  const [isSubmitting, setIsSubmitting] = useState(false)
  const nameInputRef = useRef<HTMLInputElement>(null)
  const isFood = article.articleType === 'FoodArticle'

  useEffect(() => {
    nameInputRef.current?.focus()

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

    const parsedPrice = Number(priceHt)
    if (
      !name.trim()
      || !priceHt.trim()
      || !Number.isFinite(parsedPrice)
      || parsedPrice < 0
    ) {
      setError('Le nom et un prix HT positif ou nul sont requis.')
      return
    }

    if (isFood && !expirationDate) {
      setError("La date d'expiration est requise.")
      return
    }

    const request: UpdateArticleRequest = isFood
      ? {
          name: name.trim(),
          priceHt: parsedPrice,
          type: 'food',
          expirationDate,
          consumptionType,
        }
      : {
          name: name.trim(),
          priceHt: parsedPrice,
          type: 'nonFood',
          packagingLevel,
        }

    setIsSubmitting(true)

    try {
      await updateArticle(article.ean13, request)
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
        aria-labelledby="edit-modal-title"
        aria-modal="true"
        className="max-h-[calc(100vh-2rem)] w-full max-w-lg overflow-y-auto rounded-md bg-white p-6 shadow-xl"
        role="dialog"
      >
        <h2 id="edit-modal-title" className="text-lg font-semibold text-gray-950">
          Modifier l'article
        </h2>
        <p className="mt-1 font-mono text-sm text-gray-500">EAN {article.ean13}</p>

        <form className="mt-5 space-y-4" onSubmit={handleSubmit}>
          <div>
            <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="edit-name">
              Nom
            </label>
            <input
              className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
              disabled={isSubmitting}
              id="edit-name"
              maxLength={200}
              onChange={(event) => setName(event.target.value)}
              ref={nameInputRef}
              required
              value={name}
            />
          </div>

          <div>
            <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="edit-price">
              Prix HT
            </label>
            <input
              className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
              disabled={isSubmitting}
              id="edit-price"
              min="0"
              onChange={(event) => setPriceHt(event.target.value)}
              required
              step="0.01"
              type="number"
              value={priceHt}
            />
          </div>

          {isFood ? (
            <>
              <div>
                <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="edit-expiration">
                  Date d'expiration
                </label>
                <input
                  className="w-full rounded border border-gray-300 px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                  disabled={isSubmitting}
                  id="edit-expiration"
                  onChange={(event) => setExpirationDate(event.target.value)}
                  required
                  type="date"
                  value={expirationDate}
                />
              </div>
              <div>
                <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="edit-consumption">
                  Consommation
                </label>
                <select
                  className="w-full rounded border border-gray-300 bg-white px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                  disabled={isSubmitting}
                  id="edit-consumption"
                  onChange={(event) =>
                    setConsumptionType(event.target.value as ConsumptionType)
                  }
                  value={consumptionType}
                >
                  <option value="takeaway">À emporter</option>
                  <option value="dineIn">Sur place</option>
                  <option value="both">À emporter et sur place</option>
                </select>
              </div>
            </>
          ) : (
            <div>
              <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="edit-packaging">
                État du conditionnement
              </label>
              <select
                className="w-full rounded border border-gray-300 bg-white px-3 py-2 outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
                disabled={isSubmitting}
                id="edit-packaging"
                onChange={(event) =>
                  setPackagingLevel(event.target.value as PackagingLevel)
                }
                value={packagingLevel}
              >
                <option value="new">Neuf</option>
                <option value="refurbished">Reconditionné</option>
                <option value="unsalable">Invendable</option>
              </select>
            </div>
          )}

          {error && <p className="text-sm text-red-700" role="alert">{error}</p>}

          <div className="flex justify-end gap-3 pt-2">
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
