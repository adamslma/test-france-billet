import { useEffect, useState } from 'react'
import type { MouseEvent } from 'react'
import { deleteArticle } from '../services/articleService'
import type { ArticleResponse } from '../types/article'
import { getErrorMessage } from '../utils/getErrorMessage'

interface DeleteArticleModalProps {
  article: ArticleResponse
  onClose: () => void
  onSuccess: () => Promise<void>
}

export function DeleteArticleModal({
  article,
  onClose,
  onSuccess,
}: DeleteArticleModalProps) {
  const [isSubmitting, setIsSubmitting] = useState(false)
  const [error, setError] = useState<string | null>(null)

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

  async function handleDelete() {
    setError(null)
    setIsSubmitting(true)

    try {
      await deleteArticle(article.ean13)
      await onSuccess()
    } catch (deleteError) {
      setError(getErrorMessage(deleteError))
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
        aria-labelledby="delete-modal-title"
        aria-modal="true"
        className="w-full max-w-md rounded-md bg-white p-6 shadow-xl"
        role="alertdialog"
      >
        <h2 id="delete-modal-title" className="text-lg font-semibold text-gray-950">
          Supprimer l'article
        </h2>
        <p className="mt-2 text-sm text-gray-600">
          L'article <strong>{article.name}</strong> et tout son historique seront supprimés définitivement.
        </p>

        {error && <p className="mt-3 text-sm text-red-700" role="alert">{error}</p>}

        <div className="mt-6 flex justify-end gap-3">
          <button
            className="rounded border border-gray-300 bg-white px-4 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 disabled:opacity-60"
            disabled={isSubmitting}
            onClick={onClose}
            type="button"
          >
            Annuler
          </button>
          <button
            className="rounded bg-red-700 px-4 py-2 text-sm font-medium text-white hover:bg-red-800 disabled:opacity-60"
            disabled={isSubmitting}
            onClick={() => void handleDelete()}
            type="button"
          >
            {isSubmitting ? 'Suppression...' : 'Supprimer'}
          </button>
        </div>
      </div>
    </div>
  )
}
